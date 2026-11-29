using NetTopologySuite.Algorithm;
using NetTopologySuite.Geometries;
using Shared.Foundation.Common.Exceptions;
using Shared.Foundation.Common.Extensions;
using Shared.Foundation.Domain.ValueObjects.Spatial;

namespace Shared.Foundation.Tests.Spatial;

public sealed class GeometryConversionTests
{
    [Test]
    public async Task ToPoint_MapsLongitudeToXAndLatitudeToY()
    {
        var point = SpatialTestContext.London.ToPoint();

        await Assert.That(point.X).IsEqualTo(-0.1278);
        await Assert.That(point.Y).IsEqualTo(51.5074);
        await Assert.That(point.SRID).IsEqualTo(4326);
        await Assert.That(point.ToGeoPoint()).IsEqualTo(SpatialTestContext.London);
    }

    [Test]
    public async Task ToGeoPoint_RejectsNonWgs84Srid()
    {
        var mercator = new GeometryFactory(new PrecisionModel(), 3857).CreatePoint(new Coordinate(10, 10));

        var exception = Assert.Throws<ValidationException>(() => mercator.ToGeoPoint());

        await Assert.That(exception.Errors["point"][0]).Contains("SRID 4326");
    }

    [Test]
    public async Task ToGeoPoint_RejectsEmptyAndOutOfRangePoints()
    {
        var empty = SpatialTestContext.Wgs84.CreatePoint();
        var outOfRange = SpatialTestContext.Wgs84.CreatePoint(new Coordinate(200, 10));

        await Assert.That(() => empty.ToGeoPoint()).Throws<ValidationException>();
        await Assert.That(() => outOfRange.ToGeoPoint()).Throws<ValidationException>();
    }

    [Test]
    public async Task ToPolygon_OrientsShellCounterClockwiseAndHolesClockwise()
    {
        GeoPoint[] clockwiseShell = [new(0, 0), new(2, 0), new(2, 2), new(0, 2)];
        GeoPoint[] counterClockwiseHole = [new(0.5, 0.5), new(0.5, 1.5), new(1.5, 1.5), new(1.5, 0.5)];

        var polygon = new GeoPolygon(clockwiseShell, [counterClockwiseHole]).ToPolygon();

        await Assert.That(polygon.SRID).IsEqualTo(4326);
        await Assert.That(Orientation.IsCCW(polygon.Shell.CoordinateSequence)).IsTrue();
        await Assert.That(Orientation.IsCCW(polygon.Holes[0].CoordinateSequence)).IsFalse();
        await Assert.That(polygon.IsValid).IsTrue();
    }

    [Test]
    public async Task Polygon_RoundTripsWhenAlreadyCounterClockwise()
    {
        var original = new GeoPolygon(
            [new(0, 0), new(0, 2), new(2, 2), new(2, 0)],
            [[new(0.5, 0.5), new(1.5, 0.5), new(1.5, 1.5), new(0.5, 1.5)]]);

        await Assert.That(original.ToPolygon().ToGeoPolygon()).IsEqualTo(original);
    }

    [Test]
    public async Task MultiPolygon_RoundTrips()
    {
        GeoPolygon[] polygons =
        [
            new([new(0, 0), new(0, 1), new(1, 1)]),
            new([new(5, 5), new(5, 6), new(6, 6)]),
        ];

        var multiPolygon = polygons.ToMultiPolygon();
        var restored = multiPolygon.ToGeoPolygons();

        await Assert.That(multiPolygon.NumGeometries).IsEqualTo(2);
        await Assert.That(multiPolygon.SRID).IsEqualTo(4326);
        await Assert.That(restored.Count).IsEqualTo(2);
        await Assert.That(restored[1].ExteriorRing.Contains(new GeoPoint(6, 6))).IsTrue();
    }

    [Test]
    public async Task LineString_RoundTripsAndRequiresTwoPositions()
    {
        GeoPoint[] route = [SpatialTestContext.London, SpatialTestContext.Paris];

        var line = route.ToLineString();

        await Assert.That(line.SRID).IsEqualTo(4326);
        await Assert.That(line.ToGeoPoints()).IsEquivalentTo(route);
        await Assert.That(() => new[] { SpatialTestContext.London }.ToLineString()).Throws<ValidationException>();
    }
}
