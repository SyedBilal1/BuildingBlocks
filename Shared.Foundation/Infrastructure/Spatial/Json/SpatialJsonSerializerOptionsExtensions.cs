using NetTopologySuite;
using NetTopologySuite.Geometries;
using NetTopologySuite.IO.Converters;
using Shared.Foundation.Common.Constants;

namespace Shared.Foundation.Infrastructure.Spatial.Json;

/// <summary>
/// Registers RFC 7946 GeoJSON converters for NetTopologySuite geometries/features and the spatial value objects.
/// </summary>
public static class SpatialJsonSerializerOptionsExtensions
{
    /// <summary>
    /// Adds the converters once; repeated calls are ignored. Parsed geometries use SRID 4326 and written polygons
    /// use counter-clockwise exterior rings.
    /// </summary>
    public static JsonSerializerOptions AddSpatialConverters(this JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.Converters.Any(converter => converter is GeoJsonConverterFactory))
        {
            return options;
        }

        options.Converters.Add(CreateGeoJsonConverterFactory());
        options.Converters.Add(new GeoPointJsonConverter());
        options.Converters.Add(new GeoPolygonJsonConverter());
        options.Converters.Add(new BoundingBoxJsonConverter());
        return options;
    }

    internal static GeoJsonConverterFactory CreateGeoJsonConverterFactory() =>
        new(
            NtsGeometryServices.Instance.CreateGeometryFactory(FoundationConstants.Spatial.Wgs84Srid),
            false,
            GeoJsonConverterFactory.DefaultIdPropertyName,
            RingOrientationOption.EnforceRfc9746);
}
