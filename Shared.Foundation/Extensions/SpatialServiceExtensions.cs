using Shared.Foundation.Infrastructure.Spatial;
using HttpJsonOptions = Microsoft.AspNetCore.Http.Json.JsonOptions;
using MvcJsonOptions = Microsoft.AspNetCore.Mvc.JsonOptions;

namespace Shared.Foundation.Extensions;

/// <summary>
/// Extension methods for registering spatial/GIS services.
/// </summary>
public static class SpatialServiceExtensions
{
    /// <summary>
    /// Registers <see cref="IGeometryFactoryProvider"/>, <see cref="ICoordinateTransformationProvider"/>,
    /// <see cref="ISpatialService"/>, and <see cref="IGeometrySerializer"/> as singletons, binds
    /// <see cref="SpatialOptions"/> from the <c>Spatial</c> section (validated at startup), and adds GeoJSON
    /// converters to ASP.NET Core JSON options unless <see cref="SpatialOptions.ConfigureHttpJsonOptions"/> is false.
    /// </summary>
    /// <remarks>
    /// EF Core spatial columns additionally require <c>Database:UseNetTopologySuite=true</c> (or
    /// <c>UseNetTopologySuite()</c> on the provider options) and <c>ApplySpatialConventions</c> in <c>OnModelCreating</c>.
    /// </remarks>
    public static IServiceCollection AddBuildingBlocksSpatial(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<SpatialOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var options = services.AddOptions<SpatialOptions>().Bind(configuration.GetSection(SpatialOptions.SectionName));
        if (configure is not null)
        {
            options.Configure(configure);
        }

        options.ValidateOnStart();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<SpatialOptions>, SpatialOptionsValidator>());

        services.TryAddSingleton<IGeometryFactoryProvider, GeometryFactoryProvider>();
        services.TryAddSingleton<ICoordinateTransformationProvider, CoordinateTransformationProvider>();
        services.TryAddSingleton<ISpatialService, SpatialService>();
        services.TryAddSingleton<IGeometrySerializer, GeometrySerializer>();

        services.TryAddEnumerable(ServiceDescriptor.Singleton<IConfigureOptions<HttpJsonOptions>, SpatialJsonOptionsSetup>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IConfigureOptions<MvcJsonOptions>, SpatialJsonOptionsSetup>());

        return services;
    }
}
