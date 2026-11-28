namespace Shared.Foundation.Extensions;

/// <summary>
/// Main extension method for registering all Shared Foundation services.
/// </summary>
public static class SharedFoundationServiceExtensions
{
    private const string LuckyPennyLicenseConfigurationKey = "LUCKYPENNY_LICENSE_KEY";
    private const string LuckyPennyLicenseSectionKey = "LuckyPennyLicense:LicenseKey";
    private const string LuckyPennySecretSectionKey = "LuckyPennyLicense:SecretKey";
    private const string AsposeLicensePathConfigurationKey = "ASPOSE_LICENSE_PATH";
    private const string AsposeLicensePathSectionKey = "AsposeLicense:LicensePath";

    public static IServiceCollection AddSharedFoundation(
        this IServiceCollection services,
        IConfiguration configuration,
        params Assembly[] applicationAssemblies)
        => services.AddSharedFoundation(configuration, _ => { }, applicationAssemblies);

    public static IServiceCollection AddSharedFoundation(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<SharedFoundationOptions> configure,
        params Assembly[] applicationAssemblies)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(configure);
        ArgumentNullException.ThrowIfNull(applicationAssemblies);
        if (applicationAssemblies.Length == 0 || applicationAssemblies.Any(assembly => assembly is null))
        {
            throw new ArgumentException("Supply at least one non-null application assembly.", nameof(applicationAssemblies));
        }

        var options = new SharedFoundationOptions();
        configure(options);
        var assemblies = applicationAssemblies.Distinct().ToArray();
        var licenseKey = new[]
            {
                LuckyPennyLicenseConfigurationKey,
                LuckyPennyLicenseSectionKey,
                LuckyPennySecretSectionKey,
            }
            .Select(key => configuration[key])
            .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value)
                && !string.Equals(value, LuckyPennyLicenseConfigurationKey, StringComparison.Ordinal));

        services.AddLogging();
        services.AddSharedFoundationLogging();
        services.PostConfigure<LoggerFilterOptions>(filters =>
        {
            var providers = filters.Rules.Select(rule => rule.ProviderName).Append(null).Distinct().ToArray();
            foreach (var provider in providers)
            {
                filters.Rules.Add(new LoggerFilterRule(provider, "LuckyPennySoftware.MediatR.License", LogLevel.None, null));
                filters.Rules.Add(new LoggerFilterRule(provider, "LuckyPennySoftware.AutoMapper.License", LogLevel.None, null));
            }
        });

        if (options.IncludeIdempotencyBehavior)
        {
            services.TryAddSingleton<IIdempotencyStore, InMemoryIdempotencyStore>();
        }

        services.AddMediatR(mediator =>
        {
            mediator.RegisterServicesFromAssemblies(assemblies);
            if (licenseKey is not null)
            {
                mediator.LicenseKey = licenseKey;
            }

            if (options.IncludeLoggingBehavior)
            {
                mediator.AddOpenBehavior(typeof(LoggingBehavior<,>));
            }

            if (options.IncludeCachingBehavior)
            {
                mediator.AddOpenBehavior(typeof(CachingBehavior<,>));
            }

            if (options.IncludeValidationBehavior)
            {
                mediator.AddOpenBehavior(typeof(ValidationBehavior<,>));
            }

            if (options.IncludeIdempotencyBehavior)
            {
                mediator.AddOpenBehavior(typeof(IdempotencyBehavior<,>));
            }

            if (options.IncludeTransactionBehavior)
            {
                mediator.AddOpenBehavior(typeof(TransactionBehavior<,>));
            }
        });

        services.AddAutoMapper(mapper =>
        {
            if (licenseKey is not null)
            {
                mapper.LicenseKey = licenseKey;
            }
        }, assemblies);

        var asposeLicensePath = options.AsposeLicensePath
            ?? new[] { AsposeLicensePathConfigurationKey, AsposeLicensePathSectionKey }
                .Select(key => configuration[key])
                .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));

        services.AddAsposeExcel(options.RequireAsposeLicense, asposeLicensePath);

        return services;
    }

    /// <summary>
    /// Registers all Shared Foundation services including persistence.
    /// </summary>
    /// <typeparam name="TContext">The DbContext type.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The configuration.</param>
    /// <param name="applicationAssemblies">The assemblies containing handlers and mapping profiles.</param>
    /// <param name="connectionStringName">The connection string name (default: "DefaultConnection").</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddSharedFoundationWithPersistence<TContext>(
        this IServiceCollection services,
        IConfiguration configuration,
        Assembly[] applicationAssemblies,
        string connectionStringName = "DefaultConnection")
        where TContext : DbContext
    {
        services.AddSharedFoundation(configuration, applicationAssemblies);

        services.AddPersistence<TContext>(configuration, connectionStringName);

        return services;
    }
}
