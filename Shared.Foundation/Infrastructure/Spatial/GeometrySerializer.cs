using NetTopologySuite;
using NetTopologySuite.Geometries;
using NetTopologySuite.IO;
using Shared.Foundation.Common.Constants;
using Shared.Foundation.Infrastructure.Spatial.Json;

namespace Shared.Foundation.Infrastructure.Spatial;

/// <summary>
/// WKT and RFC 7946 GeoJSON <see cref="IGeometrySerializer"/> built on NetTopologySuite.
/// </summary>
public sealed class GeometrySerializer(IGeometryFactoryProvider geometryFactories) : IGeometrySerializer
{
    private static readonly JsonSerializerOptions GeoJsonOptions = new JsonSerializerOptions().AddSpatialConverters();
    private static readonly ConcurrentDictionary<int, NtsGeometryServices> ReaderServices = new();

    public string ToWkt(Geometry geometry)
    {
        ArgumentNullException.ThrowIfNull(geometry);
        return new WKTWriter().Write(geometry);
    }

    public Geometry FromWkt(string wkt, int? srid = null)
    {
        if (string.IsNullOrWhiteSpace(wkt))
        {
            throw new ValidationException(nameof(wkt), "WKT text is required.");
        }

        var reader = new WKTReader(ReaderServices.GetOrAdd(
            srid ?? geometryFactories.DefaultSrid,
            static defaultSrid => new NtsGeometryServices(new PrecisionModel(), defaultSrid)));
        try
        {
            return reader.Read(wkt);
        }
        catch (Exception exception) when (exception is ParseException or ArgumentException)
        {
            throw new ValidationException(nameof(wkt), $"Invalid WKT: {exception.Message}");
        }
    }

    public string ToGeoJson(Geometry geometry)
    {
        ArgumentNullException.ThrowIfNull(geometry);
        if (geometry.SRID != FoundationConstants.Spatial.Wgs84Srid)
        {
            throw new ValidationException(
                nameof(geometry),
                $"GeoJSON requires SRID {FoundationConstants.Spatial.Wgs84Srid} (RFC 7946); transform SRID {geometry.SRID} first.");
        }

        return JsonSerializer.Serialize(geometry, GeoJsonOptions);
    }

    public Geometry FromGeoJson(string geoJson)
    {
        if (string.IsNullOrWhiteSpace(geoJson))
        {
            throw new ValidationException(nameof(geoJson), "GeoJSON text is required.");
        }

        try
        {
            return JsonSerializer.Deserialize<Geometry>(geoJson, GeoJsonOptions)
                ?? throw new ValidationException(nameof(geoJson), "GeoJSON geometry must not be null.");
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException)
        {
            throw new ValidationException(nameof(geoJson), $"Invalid GeoJSON geometry: {exception.Message}");
        }
    }
}
