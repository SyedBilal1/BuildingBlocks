using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NetTopologySuite.IO.Converters;
using ProjNet.CoordinateSystems;
using Shared.Foundation.Application.Interfaces.Spatial;
using Shared.Foundation.Extensions;
using Shared.Foundation.Infrastructure.Spatial;
using HttpJsonOptions = Microsoft.AspNetCore.Http.Json.JsonOptions;
using MvcJsonOptions = Microsoft.AspNetCore.Mvc.JsonOptions;

namespace Shared.Foundation.Tests.Spatial;

public sealed class SpatialServiceExtensionsTests
{
    [Test]
    public async Task AddBuildingBlocksSpatial_RegistersSingletonServicesWithWgs84Default()
    {
        await using var provider = BuildProvider();

        await Assert.That(provider.GetRequiredService<IGeometryFactoryProvider>().DefaultSrid).IsEqualTo(4326);
        await Assert.That(ReferenceEquals(
            provider.GetRequiredService<ISpatialService>(),
            provider.GetRequiredService<ISpatialService>())).IsTrue();
        await Assert.That(provider.GetRequiredService<IGeometrySerializer>()).IsTypeOf<GeometrySerializer>();
        await Assert.That(provider.GetRequiredService<ICoordinateTransformationProvider>().IsRegistered(3857)).IsTrue();
    }

    [Test]
    public async Task AddBuildingBlocksSpatial_BindsConfigurationAndCustomCoordinateSystems()
    {
        await using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["Spatial:DefaultSrid"] = "3857",
            ["Spatial:CoordinateSystems:990033"] = ProjectedCoordinateSystem.WGS84_UTM(33, true).WKT,
        });

        await Assert.That(provider.GetRequiredService<IGeometryFactoryProvider>().DefaultSrid).IsEqualTo(3857);
        await Assert.That(provider.GetRequiredService<ICoordinateTransformationProvider>().IsRegistered(990_033)).IsTrue();
    }

    [Test]
    public async Task AddBuildingBlocksSpatial_ConfigureDelegateOverridesConfiguration()
    {
        await using var provider = BuildProvider(
            new Dictionary<string, string?> { ["Spatial:DefaultSrid"] = "3857" },
            options => options.DefaultSrid = 32631);

        await Assert.That(provider.GetRequiredService<IGeometryFactoryProvider>().DefaultSrid).IsEqualTo(32631);
    }

    [Test]
    [Arguments("Spatial:DefaultSrid", "12345", "DefaultSrid 12345")]
    [Arguments("Spatial:CoordinateSystems:990001", "NOT A WKT", "CoordinateSystems:990001")]
    public async Task AddBuildingBlocksSpatial_RejectsInvalidOptions(string key, string value, string expectedFailure)
    {
        await using var provider = BuildProvider(new Dictionary<string, string?> { [key] = value });

        var exception = Assert.Throws<OptionsValidationException>(
            () => _ = provider.GetRequiredService<IOptions<SpatialOptions>>().Value);

        await Assert.That(exception.Message).Contains(expectedFailure);
    }

    [Test]
    public async Task AddBuildingBlocksSpatial_ValidatesOptionsOnHostStart()
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["Spatial:DefaultSrid"] = "12345" });
        builder.Services.AddBuildingBlocksSpatial(builder.Configuration);
        using var host = builder.Build();

        await Assert.That(() => host.StartAsync()).Throws<OptionsValidationException>();
    }

    [Test]
    public async Task AddBuildingBlocksSpatial_AddsGeoJsonConvertersToHttpAndMvcJsonOptions()
    {
        await using var provider = BuildProvider();

        var http = provider.GetRequiredService<IOptions<HttpJsonOptions>>().Value.SerializerOptions;
        var mvc = provider.GetRequiredService<IOptions<MvcJsonOptions>>().Value.JsonSerializerOptions;

        await Assert.That(http.Converters.OfType<GeoJsonConverterFactory>().Count()).IsEqualTo(1);
        await Assert.That(mvc.Converters.OfType<GeoJsonConverterFactory>().Count()).IsEqualTo(1);
    }

    [Test]
    public async Task AddBuildingBlocksSpatial_CanLeaveHttpJsonOptionsUntouched()
    {
        await using var provider = BuildProvider(
            new Dictionary<string, string?> { ["Spatial:ConfigureHttpJsonOptions"] = "false" });

        var http = provider.GetRequiredService<IOptions<HttpJsonOptions>>().Value.SerializerOptions;

        await Assert.That(http.Converters.OfType<GeoJsonConverterFactory>().Any()).IsFalse();
    }

    [Test]
    public async Task AddBuildingBlocksSpatial_IsIdempotent()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().Build();

        services.AddBuildingBlocksSpatial(configuration).AddBuildingBlocksSpatial(configuration);

        await Assert.That(services.Count(d => d.ServiceType == typeof(ISpatialService))).IsEqualTo(1);
        await Assert.That(services.Count(d => d.ServiceType == typeof(IValidateOptions<SpatialOptions>))).IsEqualTo(1);
    }

    private static ServiceProvider BuildProvider(
        Dictionary<string, string?>? settings = null,
        Action<SpatialOptions>? configure = null)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings ?? []).Build();
        var services = new ServiceCollection();
        services.AddBuildingBlocksSpatial(configuration, configure);
        return services.BuildServiceProvider();
    }
}
