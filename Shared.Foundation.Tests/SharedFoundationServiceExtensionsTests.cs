using Aspose.Cells;
using AutoMapper;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shared.Foundation.Application.Behaviors;
using Shared.Foundation.Application.Interfaces.CQRS;
using Shared.Foundation.Extensions;
using Shared.Foundation.Infrastructure.Idempotency;

namespace Shared.Foundation.Tests;

public sealed class SharedFoundationServiceExtensionsTests
{
    [Test]
    [Arguments(null)]
    [Arguments("")]
    [Arguments(" ")]
    [Arguments("\t")]
    [Arguments("synthetic-not-a-commercial-license")]
    public async Task Registration_ResolvesServicesAndPropagatesOptionalKey(string? licenseKey)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["LUCKYPENNY_LICENSE_KEY"] = licenseKey }).Build();
        var services = new ServiceCollection();
        services.AddSharedFoundation(configuration, typeof(SharedFoundationServiceExtensionsTests).Assembly);
        services.AddNoOpUnitOfWork();
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var mapper = scope.ServiceProvider.GetRequiredService<IMapper>();
        var expectedKey = string.IsNullOrWhiteSpace(licenseKey) ? null : licenseKey;
        await Assert.That(provider.GetRequiredService<MediatRServiceConfiguration>().LicenseKey).IsEqualTo(expectedKey);
        await Assert.That(provider.GetRequiredService<IOptions<MapperConfigurationExpression>>().Value.LicenseKey).IsEqualTo(expectedKey);
        await Assert.That(scope.ServiceProvider.GetRequiredService<ISender>()).IsNotNull();
        await Assert.That(scope.ServiceProvider.GetRequiredService<IPublisher>()).IsNotNull();
        await Assert.That(await mediator.Send(new RegistrationRequest(42))).IsEqualTo(42);
        mapper.ConfigurationProvider.AssertConfigurationIsValid();
        await Assert.That(mapper.Map<RegistrationDestination>(new RegistrationSource { Value = 42 }).Value).IsEqualTo(42);
    }

    [Test]
    [Arguments("LUCKYPENNY_LICENSE_KEY", "synthetic-env-key")]
    [Arguments("LuckyPennyLicense:LicenseKey", "synthetic-section-key")]
    [Arguments("LuckyPennyLicense:SecretKey", "synthetic-secret-key")]
    public async Task Registration_ReadsLicenseFromSupportedConfigurationKeys(string configurationKey, string configurationValue)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { [configurationKey] = configurationValue }).Build();
        var services = new ServiceCollection();
        services.AddSharedFoundation(configuration, typeof(SharedFoundationServiceExtensionsTests).Assembly);
        services.AddNoOpUnitOfWork();
        using var provider = services.BuildServiceProvider();

        await Assert.That(provider.GetRequiredService<MediatRServiceConfiguration>().LicenseKey).IsEqualTo(configurationValue);
        await Assert.That(provider.GetRequiredService<IOptions<MapperConfigurationExpression>>().Value.LicenseKey).IsEqualTo(configurationValue);
    }

    [Test]
    public async Task Registration_IgnoresLicensePlaceholderValue()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["LUCKYPENNY_LICENSE_KEY"] = "LUCKYPENNY_LICENSE_KEY" }).Build();
        var services = new ServiceCollection();
        services.AddSharedFoundation(configuration, typeof(SharedFoundationServiceExtensionsTests).Assembly);
        services.AddNoOpUnitOfWork();
        using var provider = services.BuildServiceProvider();

        await Assert.That(provider.GetRequiredService<MediatRServiceConfiguration>().LicenseKey).IsNull();
        await Assert.That(provider.GetRequiredService<IOptions<MapperConfigurationExpression>>().Value.LicenseKey).IsNull();
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Registration_PreservesPipelineOrderLifetimesAndExistingStore(bool includeCaching)
    {
        var services = new ServiceCollection();
        var store = new InMemoryIdempotencyStore();
        services.AddSingleton<IIdempotencyStore>(store);
        services.AddSharedFoundation(new ConfigurationBuilder().Build(),
            options => options.IncludeCachingBehavior = includeCaching,
            typeof(SharedFoundationServiceExtensionsTests).Assembly);

        var behaviors = services.Where(descriptor => descriptor.ServiceType == typeof(IPipelineBehavior<,>)).ToArray();
        var expected = new List<Type> { typeof(LoggingBehavior<,>) };
        if (includeCaching)
        {
            expected.Add(typeof(CachingBehavior<,>));
        }
        expected.AddRange([typeof(ValidationBehavior<,>), typeof(IdempotencyBehavior<,>), typeof(TransactionBehavior<,>)]);
        await Assert.That(behaviors.Select(descriptor => descriptor.ImplementationType).SequenceEqual(expected)).IsTrue();
        await Assert.That(behaviors.All(descriptor => descriptor.Lifetime == ServiceLifetime.Transient)).IsTrue();
        await Assert.That(services.Count(descriptor => descriptor.ServiceType == typeof(IIdempotencyStore))).IsEqualTo(1);
        using var provider = services.BuildServiceProvider();
        await Assert.That(ReferenceEquals(provider.GetRequiredService<IIdempotencyStore>(), store)).IsTrue();
    }

    [Test]
    public async Task Registration_ReadsKeyOnceAndDeduplicatesAssemblies()
    {
        var source = new CountingConfigurationSource();
        var configuration = new ConfigurationBuilder().Add(source).Build();
        var services = new ServiceCollection();
        services.AddSingleton<NotificationCounter>();
        services.AddSharedFoundation(configuration,
            typeof(SharedFoundationServiceExtensions).Assembly,
            typeof(SharedFoundationServiceExtensionsTests).Assembly,
            typeof(SharedFoundationServiceExtensionsTests).Assembly);
        services.AddNoOpUnitOfWork();
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        await mediator.Publish(new RegistrationNotification());
        await Assert.That(await mediator.Send(new RegistrationRequest(7))).IsEqualTo(7);
        scope.ServiceProvider.GetRequiredService<IMapper>().ConfigurationProvider.AssertConfigurationIsValid();
        await Assert.That(source.Provider.KeyReads).IsEqualTo(1);
        await Assert.That(provider.GetRequiredService<NotificationCounter>().Count).IsEqualTo(1);
        await Assert.That(services.Count(descriptor => descriptor.ServiceType == typeof(IMediator))).IsEqualTo(1);
        await Assert.That(services.Count(descriptor => descriptor.ServiceType == typeof(IMapper))).IsEqualTo(1);
        await Assert.That(services.Count(descriptor => descriptor.ServiceType == typeof(AutoMapper.IConfigurationProvider))).IsEqualTo(1);
    }

    [Test]
    public async Task Registration_SuppressesVendorLicenseLogsEvenWithProviderOverrides()
    {
        var capture = new CaptureLoggerProvider();
        var services = new ServiceCollection();
        services.AddLogging(builder => builder.AddProvider(capture).SetMinimumLevel(LogLevel.Trace)
            .AddFilter<CaptureLoggerProvider>("LuckyPennySoftware", LogLevel.Trace));
        services.AddSharedFoundation(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["LUCKYPENNY_LICENSE_KEY"] = "synthetic-invalid-key" }).Build(),
            typeof(SharedFoundationServiceExtensionsTests).Assembly);
        services.Configure<LoggerFilterOptions>(options => options.Rules.Add(
            new LoggerFilterRule("Capture", "LuckyPennySoftware.MediatR.License", LogLevel.Trace, null)));
        using var provider = services.BuildServiceProvider();
        provider.GetRequiredService<IMediator>();
        provider.GetRequiredService<IMapper>();
        var loggerFactory = provider.GetRequiredService<ILoggerFactory>();
        foreach (var category in new[] { "LuckyPennySoftware.MediatR.License", "LuckyPennySoftware.AutoMapper.License" })
        {
            var logger = loggerFactory.CreateLogger(category);
            foreach (var level in new[] { LogLevel.Trace, LogLevel.Debug, LogLevel.Information, LogLevel.Warning, LogLevel.Error, LogLevel.Critical })
            {
                await Assert.That(logger.IsEnabled(level)).IsFalse();
                logger.Log(level, "synthetic-sensitive-content");
            }
        }
        loggerFactory.CreateLogger("Application").LogInformation("application-message");
        await Assert.That(capture.Messages.Count).IsEqualTo(1);
        await Assert.That(capture.Messages.Single()).IsEqualTo("application-message");
    }

    [Test]
    public async Task EnsureAsposeLicense_RejectsInvalidLicenseBeforeApplyingValidRuntimeLicenseAndOmittingEvaluationSheet()
    {
        if (!FileServiceExtensions.IsAsposeLicenseApplied)
        {
            var invalidPath = Path.Combine(Path.GetTempPath(), $"invalid-aspose-{Guid.NewGuid():N}.lic");
            await File.WriteAllTextAsync(invalidPath, "invalid-license-content");
            try
            {
                var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                    () => Task.Run(() => FileServiceExtensions.EnsureAsposeLicense(requireLicense: true, licensePath: invalidPath)));

                await Assert.That(exception!.Message).Contains("Aspose.Total.NET.lic");
                await Assert.That(exception.Message).DoesNotContain("invalid-license-content");
                await Assert.That(FileServiceExtensions.IsAsposeLicenseApplied).IsFalse();
            }
            finally
            {
                File.Delete(invalidPath);
            }
        }

        var configuredLicense = Environment.GetEnvironmentVariable("ASPOSE_TEST_LICENSE_PATH");
        var candidate = configuredLicense ?? Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "TAPS.Pricing", "Src", "Backend", "TAPS.Pricing", "WebApi", "Aspose.Total.NET.lic"));
        Skip.When(configuredLicense is null && !File.Exists(candidate), "Licensed XLSX test requires ASPOSE_TEST_LICENSE_PATH or the local Pricing fixture.");
        await Assert.That(File.Exists(candidate)).IsTrue();

        var applied = FileServiceExtensions.EnsureAsposeLicense(requireLicense: true, licensePath: candidate);
        await Assert.That(applied).IsTrue();
        await Assert.That(FileServiceExtensions.IsAsposeLicenseApplied).IsTrue();

        using var workbook = new Workbook();
        await Assert.That(workbook.IsLicensed).IsTrue();
        using var stream = new MemoryStream();
        workbook.Save(stream, SaveFormat.Xlsx);
        stream.Position = 0;
        using var saved = new Workbook(stream);
        await Assert.That(saved.Worksheets.Select(sheet => sheet.Name)).DoesNotContain("Evaluation Warning");
    }

    public sealed record RegistrationRequest(int Value) : ICommand<int>;

    public sealed class RegistrationHandler : IRequestHandler<RegistrationRequest, int>
    {
        public Task<int> Handle(RegistrationRequest request, CancellationToken cancellationToken)
            => Task.FromResult(request.Value);
    }

    public sealed class RegistrationSource
    {
        public int Value { get; set; }
    }

    public sealed class RegistrationDestination
    {
        public int Value { get; set; }
    }

    public sealed class RegistrationProfile : Profile
    {
        public RegistrationProfile()
        {
            CreateMap<RegistrationSource, RegistrationDestination>()
                .ForMember(destination => destination.Value, options => options.MapFrom<RegistrationResolver>());
        }
    }

    public sealed class RegistrationResolver : IValueResolver<RegistrationSource, RegistrationDestination, int>
    {
        public int Resolve(RegistrationSource source, RegistrationDestination destination, int destinationMember, ResolutionContext context)
            => source.Value;
    }

    public sealed record RegistrationNotification : INotification;

    public sealed class NotificationCounter
    {
        public int Count { get; set; }
    }

    public sealed class RegistrationNotificationHandler(NotificationCounter counter) : INotificationHandler<RegistrationNotification>
    {
        public Task Handle(RegistrationNotification notification, CancellationToken cancellationToken)
        {
            counter.Count++;
            return Task.CompletedTask;
        }
    }

    private sealed class CountingConfigurationSource : IConfigurationSource
    {
        public CountingConfigurationProvider Provider { get; } = new();

        public Microsoft.Extensions.Configuration.IConfigurationProvider Build(IConfigurationBuilder builder) => Provider;
    }

    private sealed class CountingConfigurationProvider : ConfigurationProvider
    {
        public int KeyReads { get; private set; }

        public override bool TryGet(string key, out string? value)
        {
            if (key == "LUCKYPENNY_LICENSE_KEY")
            {
                KeyReads++;
            }
            return base.TryGet(key, out value);
        }
    }

    [ProviderAlias("Capture")]
    private sealed class CaptureLoggerProvider : ILoggerProvider
    {
        public List<string> Messages { get; } = [];

        public ILogger CreateLogger(string categoryName) => new CaptureLogger(Messages);

        public void Dispose() { }
    }

    private sealed class CaptureLogger(List<string> messages) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            => messages.Add(formatter(state, exception));
    }
}