using NetTopologySuite;
using NetTopologySuite.Geometries;
using Shared.Foundation.Common.Constants;
using Shared.Foundation.Domain.ValueObjects.Spatial;

namespace Shared.Foundation.Common.Extensions;

/// <summary>
/// Converts WGS 84 value objects to and from NetTopologySuite geometries (X = longitude, Y = latitude, SRID 4326).
/// </summary>
public static class GeometryConversionExtensions
{
    private static GeometryFactory Wgs84Factory =>
        NtsGeometryServices.Instance.CreateGeometryFactory(FoundationConstants.Spatial.Wgs84Srid);

    public static Point ToPoint(this GeoPoint point)
    {
        ArgumentNullException.ThrowIfNull(point);
        return Wgs84Factory.CreatePoint(ToCoordinate(point));
    }

    /// <exception cref="ValidationException">The point is empty, not SRID 4326, or out of WGS 84 bounds.</exception>
    public static GeoPoint ToGeoPoint(this Point point)
    {
        EnsureWgs84(point, nameof(point));
        return new GeoPoint(point.Y, point.X);
    }

    /// <summary>
    /// Creates a polygon with a counter-clockwise shell and clockwise holes, as RFC 7946 and SQL Server geography expect.
    /// </summary>
    public static Polygon ToPolygon(this GeoPolygon polygon)
    {
        ArgumentNullException.ThrowIfNull(polygon);
        var factory = Wgs84Factory;
        var shell = CreateRing(factory, polygon.ExteriorRing, counterClockwise: true);
        var holes = polygon.Holes.Select(hole => CreateRing(factory, hole, counterClockwise: false)).ToArray();
        return factory.CreatePolygon(shell, holes);
    }

    /// <exception cref="ValidationException">The polygon is empty, not SRID 4326, or out of WGS 84 bounds.</exception>
    public static GeoPolygon ToGeoPolygon(this Polygon polygon)
    {
        EnsureWgs84(polygon, nameof(polygon));
        return new GeoPolygon(
            ToGeoPoints(polygon.ExteriorRing.Coordinates),
            polygon.InteriorRings.Select(ring => ToGeoPoints(ring.Coordinates)));
    }

    /// <summary>
    /// Converts a bounding box to a counter-clockwise rectangle polygon.
    /// </summary>
    public static Polygon ToPolygon(this BoundingBox boundingBox)
    {
        ArgumentNullException.ThrowIfNull(boundingBox);
        return Wgs84Factory.CreatePolygon(
        [
            new Coordinate(boundingBox.MinLongitude, boundingBox.MinLatitude),
            new Coordinate(boundingBox.MaxLongitude, boundingBox.MinLatitude),
            new Coordinate(boundingBox.MaxLongitude, boundingBox.MaxLatitude),
            new Coordinate(boundingBox.MinLongitude, boundingBox.MaxLatitude),
            new Coordinate(boundingBox.MinLongitude, boundingBox.MinLatitude),
        ]);
    }

    public static MultiPolygon ToMultiPolygon(this IEnumerable<GeoPolygon> polygons)
    {
        ArgumentNullException.ThrowIfNull(polygons);
        return Wgs84Factory.CreateMultiPolygon([.. polygons.Select(ToPolygon)]);
    }

    /// <exception cref="ValidationException">The geometry is not SRID 4326 or out of WGS 84 bounds.</exception>
    public static IReadOnlyList<GeoPolygon> ToGeoPolygons(this MultiPolygon multiPolygon)
    {
        EnsureWgs84(multiPolygon, nameof(multiPolygon), allowEmpty: true);
        return [.. multiPolygon.Geometries.Cast<Polygon>().Select(ToGeoPolygon)];
    }

    public static LineString ToLineString(this IEnumerable<GeoPoint> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        var coordinates = points.Select(ToCoordinate).ToArray();
        if (coordinates.Length < 2)
        {
            throw new ValidationException(nameof(points), "A line string needs at least two positions.");
        }

        return Wgs84Factory.CreateLineString(coordinates);
    }

    /// <exception cref="ValidationException">The line string is empty, not SRID 4326, or out of WGS 84 bounds.</exception>
    public static IReadOnlyList<GeoPoint> ToGeoPoints(this LineString lineString)
    {
        EnsureWgs84(lineString, nameof(lineString));
        return ToGeoPoints(lineString.Coordinates);
    }

    private static List<GeoPoint> ToGeoPoints(Coordinate[] coordinates) =>
        [.. coordinates.Select(coordinate => new GeoPoint(coordinate.Y, coordinate.X))];

    private static Coordinate ToCoordinate(GeoPoint point)
    {
        ArgumentNullException.ThrowIfNull(point);
        return new Coordinate(point.Longitude, point.Latitude);
    }

    private static LinearRing CreateRing(GeometryFactory factory, IReadOnlyList<GeoPoint> ring, bool counterClockwise)
    {
        var coordinates = ring.Select(ToCoordinate).ToArray();
        if (NetTopologySuite.Algorithm.Orientation.IsCCW(coordinates) != counterClockwise)
        {
            Array.Reverse(coordinates);
        }

        return factory.CreateLinearRing(coordinates);
    }

    private static void EnsureWgs84(Geometry? geometry, string propertyName, bool allowEmpty = false)
    {
        ArgumentNullException.ThrowIfNull(geometry, propertyName);
        if (geometry.IsEmpty && !allowEmpty)
        {
            throw new ValidationException(propertyName, "Geometry must not be empty.");
        }

        if (geometry.SRID != FoundationConstants.Spatial.Wgs84Srid)
        {
            throw new ValidationException(
                propertyName,
                $"Geometry must use SRID {FoundationConstants.Spatial.Wgs84Srid} (WGS 84) but uses SRID {geometry.SRID}.");
        }
    }
}
