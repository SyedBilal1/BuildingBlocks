using NetTopologySuite.Algorithm;
using Shared.Foundation.Common.Exceptions;
using Shared.Foundation.Common.Extensions;
using Shared.Foundation.Domain.ValueObjects.Spatial;

namespace Shared.Foundation.Tests.Spatial;

public sealed class BoundingBoxTests
{
    [Test]
    public async Task Constructor_RejectsInvertedLatitude()
    {
        var exception = Assert.Throws<ValidationException>(() => new BoundingBox(10, 0, 5, 1));

        await Assert.That(exception.Errors.Keys).Contains("minLatitude");
    }

    [Test]
    public async Task Constructor_RejectsAntimeridianCrossing()
    {
        var exception = Assert.Throws<ValidationException>(() => new BoundingBox(0, 170, 1, -170));

        await Assert.That(exception.Errors.Keys).Contains("minLongitude");
    }

    [Test]
    [Arguments(-91d, 0d, 0d, 0d)]
    [Arguments(0d, -181d, 0d, 0d)]
    [Arguments(0d, 0d, double.NaN, 0d)]
    public async Task Constructor_RejectsOutOfRangeBounds(double minLatitude, double minLongitude, double maxLatitude, double maxLongitude)
    {
        await Assert.That(() => new BoundingBox(minLatitude, minLongitude, maxLatitude, maxLongitude))
            .Throws<ValidationException>();
    }

    [Test]
    public async Task Contains_IncludesEdgesAndExcludesOutsidePositions()
    {
        var box = new BoundingBox(10, 20, 11, 21);

        await Assert.That(box.Contains(new GeoPoint(10.5, 20.5))).IsTrue();
        await Assert.That(box.Contains(new GeoPoint(10, 20))).IsTrue();
        await Assert.That(box.Contains(new GeoPoint(11, 21))).IsTrue();
        await Assert.That(box.Contains(new GeoPoint(11.0001, 20.5))).IsFalse();
    }

    [Test]
    public async Task Intersects_DetectsOverlapTouchAndDisjoint()
    {
        var box = new BoundingBox(0, 0, 10, 10);

        await Assert.That(box.Intersects(new BoundingBox(5, 5, 15, 15))).IsTrue();
        await Assert.That(box.Intersects(new BoundingBox(10, 10, 12, 12))).IsTrue();
        await Assert.That(box.Intersects(new BoundingBox(11, 11, 12, 12))).IsFalse();
    }

    [Test]
    public async Task FromRadius_EnclosesEveryPositionWithinTheRadius()
    {
        var context = SpatialTestContext.Create();
        var center = SpatialTestContext.London;

        var box = BoundingBox.FromRadius(center, 10_000);
        var circle = context.Service.Buffer(center, 9_999);
        var northEdge = context.Service.DistanceInMeters(center, new GeoPoint(box.MaxLatitude, center.Longitude));

        await Assert.That(circle.ExteriorRing.All(box.Contains)).IsTrue();
        await Assert.That(northEdge).IsEqualTo(10_000d).Within(0.5);
    }

    [Test]
    public async Task FromRadius_UsesFullLongitudeRangeNearPole()
    {
        var box = BoundingBox.FromRadius(new GeoPoint(89.9, 45), 50_000);

        await Assert.That(box.MinLongitude).IsEqualTo(-180d);
        await Assert.That(box.MaxLongitude).IsEqualTo(180d);
        await Assert.That(box.MaxLatitude).IsEqualTo(90d);
    }

    [Test]
    [Arguments(-1d)]
    [Arguments(double.NaN)]
    [Arguments(double.PositiveInfinity)]
    public async Task FromRadius_RejectsInvalidRadius(double radius)
    {
        var exception = Assert.Throws<ValidationException>(() => BoundingBox.FromRadius(SpatialTestContext.London, radius));

        await Assert.That(exception.Errors.Keys).Contains("radiusMeters");
    }

    [Test]
    public async Task ToPolygon_ProducesCounterClockwiseWgs84Rectangle()
    {
        var polygon = new BoundingBox(1, 2, 3, 4).ToPolygon();

        await Assert.That(polygon.SRID).IsEqualTo(4326);
        await Assert.That(polygon.Shell.Coordinates.Length).IsEqualTo(5);
        await Assert.That(Orientation.IsCCW(polygon.Shell.CoordinateSequence)).IsTrue();
        await Assert.That(polygon.EnvelopeInternal.MinX).IsEqualTo(2d);
        await Assert.That(polygon.EnvelopeInternal.MaxY).IsEqualTo(3d);
    }
}
