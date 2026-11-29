using Shared.Foundation.Common.Exceptions;
using Shared.Foundation.Domain.ValueObjects.Spatial;

namespace Shared.Foundation.Tests.Spatial;

public sealed class GeoPolygonTests
{
    private static readonly GeoPoint A = new(0, 0);
    private static readonly GeoPoint B = new(0, 1);
    private static readonly GeoPoint C = new(1, 1);

    [Test]
    public async Task Constructor_ClosesOpenRing()
    {
        var polygon = new GeoPolygon([A, B, C]);

        await Assert.That(polygon.ExteriorRing.Count).IsEqualTo(4);
        await Assert.That(polygon.ExteriorRing[^1]).IsEqualTo(A);
        await Assert.That(polygon.Holes.Count).IsEqualTo(0);
    }

    [Test]
    public async Task Constructor_KeepsAlreadyClosedRing()
    {
        var polygon = new GeoPolygon([A, B, C, A]);

        await Assert.That(polygon.ExteriorRing.Count).IsEqualTo(4);
    }

    [Test]
    public async Task Constructor_ClosesHoles()
    {
        var hole = new[] { new GeoPoint(0.2, 0.5), new GeoPoint(0.5, 0.8), new GeoPoint(0.5, 0.5) };
        var polygon = new GeoPolygon([new GeoPoint(0, 0), new GeoPoint(0, 2), new GeoPoint(2, 2), new GeoPoint(2, 0)], [hole]);

        await Assert.That(polygon.Holes.Count).IsEqualTo(1);
        await Assert.That(polygon.Holes[0].Count).IsEqualTo(4);
        await Assert.That(polygon.Holes[0][^1]).IsEqualTo(hole[0]);
    }

    [Test]
    public async Task Constructor_RejectsRingWithFewerThanThreeDistinctPositions()
    {
        var exception = Assert.Throws<ValidationException>(() => new GeoPolygon([A, B, A, B]));

        await Assert.That(exception.Errors.Keys).Contains("exteriorRing");
    }

    [Test]
    public async Task Constructor_RejectsNullPositionsAndHoles()
    {
        var nullPosition = Assert.Throws<ValidationException>(() => new GeoPolygon([A, null!, B, C]));
        var nullHole = Assert.Throws<ValidationException>(() => new GeoPolygon([A, B, C], [null!]));

        await Assert.That(nullPosition.Errors.Keys).Contains("exteriorRing");
        await Assert.That(nullHole.Errors.Keys).Contains("holes[0]");
    }

    [Test]
    public async Task Equality_ComparesRingsAndHoles()
    {
        var hole = new[] { new GeoPoint(0.2, 0.5), new GeoPoint(0.5, 0.8), new GeoPoint(0.5, 0.5) };
        GeoPoint[] shell = [new(0, 0), new(0, 2), new(2, 2), new(2, 0)];

        await Assert.That(new GeoPolygon(shell, [hole])).IsEqualTo(new GeoPolygon(shell, [hole]));
        await Assert.That(new GeoPolygon(shell, [hole]) == new GeoPolygon(shell)).IsFalse();
    }
}
