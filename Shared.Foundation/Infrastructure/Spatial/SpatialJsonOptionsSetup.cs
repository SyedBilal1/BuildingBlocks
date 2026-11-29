using Shared.Foundation.Infrastructure.Spatial.Json;
using HttpJsonOptions = Microsoft.AspNetCore.Http.Json.JsonOptions;
using MvcJsonOptions = Microsoft.AspNetCore.Mvc.JsonOptions;

namespace Shared.Foundation.Infrastructure.Spatial;

/// <summary>
/// Adds the spatial GeoJSON converters to minimal API and MVC JSON options.
/// </summary>
internal sealed class SpatialJsonOptionsSetup(IOptions<SpatialOptions> spatialOptions)
    : IConfigureOptions<HttpJsonOptions>, IConfigureOptions<MvcJsonOptions>
{
    public void Configure(HttpJsonOptions options) => Apply(options.SerializerOptions);

    public void Configure(MvcJsonOptions options) => Apply(options.JsonSerializerOptions);

    private void Apply(JsonSerializerOptions serializerOptions)
    {
        if (spatialOptions.Value.ConfigureHttpJsonOptions)
        {
            serializerOptions.AddSpatialConverters();
        }
    }
}
