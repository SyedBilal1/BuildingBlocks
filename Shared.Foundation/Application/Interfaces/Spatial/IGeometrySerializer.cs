using NetTopologySuite.Geometries;

namespace Shared.Foundation.Application.Interfaces.Spatial;

/// <summary>
/// Reads and writes geometries as Well-Known Text (WKT) and RFC 7946 GeoJSON.
/// </summary>
public interface IGeometrySerializer
{
    string ToWkt(Geometry geometry);

    /// <summary>
    /// Parses WKT and assigns <paramref name="srid"/> (or the default SRID) to the result.
    /// </summary>
    /// <exception cref="Common.Exceptions.ValidationException">The text is empty or not valid WKT.</exception>
    Geometry FromWkt(string wkt, int? srid = null);

    /// <exception cref="Common.Exceptions.ValidationException">The geometry is not in WGS 84 (SRID 4326), as RFC 7946 requires.</exception>
    string ToGeoJson(Geometry geometry);

    /// <summary>
    /// Parses a GeoJSON geometry object; the result always uses SRID 4326.
    /// </summary>
    /// <exception cref="Common.Exceptions.ValidationException">The text is empty or not a valid GeoJSON geometry.</exception>
    Geometry FromGeoJson(string geoJson);
}
