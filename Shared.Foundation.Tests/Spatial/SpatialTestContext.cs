using Microsoft.Extensions.Options;
using NetTopologySuite;
using NetTopologySuite.Geometries;
using Shared.Foundation.Domain.ValueObjects.Spatial;
using Shared.Foundation.Infrastructure.Spatial;

namespace Shared.Foundation.Tests.Spatial;

internal sealed class SpatialTestContext
{
    private SpatialTestContext(Action<SpatialOptions>? configure)
    {
        var options = new SpatialOptions();
        configure?.Invoke(options);
        var wrapped = Options.Create(options);
        Factories = new GeometryFactoryProvider(wrapped);
        Transformations = new CoordinateTransformationProvider(Factories, wrapped);
        Service = new SpatialService(Transformations);
        Serializer = new GeometrySerializer(Factories);
    }

    public static GeoPoint London { get; } = new(51.5074, -0.1278);

    public static GeoPoint Paris { get; } = new(48.8566, 2.3522);

    public static GeometryFactory Wgs84 { get; } = NtsGeometryServices.Instance.CreateGeometryFactory(4326);

    public GeometryFactoryProvider Factories { get; }

    public CoordinateTransformationProvider Transformations { get; }

    public SpatialService Service { get; }

    public GeometrySerializer Serializer { get; }

    public static SpatialTestContext Create(Action<SpatialOptions>? configure = null) => new(configure);

    /// <summary>
    /// Counter-clockwise lon/lat square.
    /// </summary>
    public static Polygon Square(double minX, double minY, double maxX, double maxY, GeometryFactory? factory = null) =>
        (factory ?? Wgs84).CreatePolygon(
        [
            new Coordinate(minX, minY),
            new Coordinate(maxX, minY),
            new Coordinate(maxX, maxY),
            new Coordinate(minX, maxY),
            new Coordinate(minX, minY),
        ]);

    /// <summary>
    /// Position <paramref name="meters"/> due north along the meridian (spherical earth).
    /// </summary>
    public static GeoPoint NorthOf(GeoPoint origin, double meters) =>
        new(origin.Latitude + meters / 6_371_008.8 * 180d / Math.PI, origin.Longitude);
}
