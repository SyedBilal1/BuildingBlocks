using NetTopologySuite.Geometries;
using Shared.Foundation.Domain.ValueObjects.Spatial;

namespace Shared.Foundation.Application.Interfaces.Spatial;

/// <summary>
/// Geodesic and topological operations over WGS 84 value objects and NetTopologySuite geometries.
/// Geometry inputs must be non-empty, topologically valid, and use a registered SRID; mismatched SRIDs are
/// reprojected to the first argument's SRID. Invalid input raises <see cref="Common.Exceptions.ValidationException"/>.
/// </summary>
public interface ISpatialService
{
    /// <summary>
    /// Great-circle distance in meters.
    /// </summary>
    double DistanceInMeters(GeoPoint from, GeoPoint to);

    double DistanceInKilometers(GeoPoint from, GeoPoint to);

    /// <summary>
    /// Shortest distance in meters: great-circle for two points, otherwise measured in the UTM zone of the combined extent.
    /// </summary>
    double DistanceInMeters(Geometry from, Geometry to);

    /// <summary>
    /// Approximates a geodesic circle as a counter-clockwise polygon.
    /// </summary>
    GeoPolygon Buffer(GeoPoint center, double radiusMeters);

    /// <summary>
    /// Buffers in meters using the UTM zone of the geometry's extent; the result keeps the input SRID.
    /// </summary>
    Geometry Buffer(Geometry geometry, double distanceMeters);

    /// <summary>
    /// Point-in-polygon test; positions on the boundary or a hole edge count as contained.
    /// </summary>
    bool Contains(GeoPolygon polygon, GeoPoint point);

    /// <summary>
    /// Returns <see langword="true"/> when no part of <paramref name="candidate"/> lies outside <paramref name="container"/> (boundary inclusive).
    /// </summary>
    bool Contains(Geometry container, Geometry candidate);

    bool Intersects(Geometry first, Geometry second);

    /// <summary>
    /// Returns <see langword="true"/> when geometries of the same dimension share interior points without either containing the other.
    /// </summary>
    bool Overlaps(Geometry first, Geometry second);

    BoundingBox GetBoundingBox(Geometry geometry);

    SpatialValidationResult Validate(Geometry? geometry);
}
