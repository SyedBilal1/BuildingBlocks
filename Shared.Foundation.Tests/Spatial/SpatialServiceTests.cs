using NetTopologySuite.Algorithm;
using NetTopologySuite.Geometries;
using Shared.Foundation.Common.Exceptions;
using Shared.Foundation.Common.Extensions;
using Shared.Foundation.Domain.ValueObjects.Spatial;

namespace Shared.Foundation.Tests.Spatial;

public sealed class SpatialServiceTests
{
    private readonly SpatialTestContext _context = SpatialTestContext.Create();

    [Test]
    public async Task DistanceInMeters_LondonToParisMatchesGreatCircle()
    {
        var meters = _context.Service.DistanceInMeters(SpatialTestContext.London, SpatialTestContext.Paris);
        var kilometers = _context.Service.DistanceInKilometers(SpatialTestContext.London, SpatialTestContext.Paris);

        await Assert.That(kilometers).IsBetween(343d, 344.5);
        await Assert.That(kilometers).IsEqualTo(meters / 1000d);
    }

    [Test]
    public async Task DistanceInMeters_IsZeroForSamePositionAndHalfCircumferenceForAntipodes()
    {
        var same = _context.Service.DistanceInMeters(SpatialTestContext.London, SpatialTestContext.London);
        var antipodal = _context.Service.DistanceInMeters(new GeoPoint(0, 0), new GeoPoint(0, 180));

        await Assert.That(same).IsEqualTo(0d);
        await Assert.That(antipodal).IsEqualTo(Math.PI * 6_371_008.8).Within(0.001);
    }

    [Test]
    public async Task DistanceInMeters_ForPointGeometriesMatchesValueObjects()
    {
        var london = SpatialTestContext.London.ToPoint();
        var parisMercator = _context.Transformations.Transform(SpatialTestContext.Paris.ToPoint(), 3857);

        var meters = _context.Service.DistanceInMeters(london, parisMercator);

        await Assert.That(meters).IsEqualTo(_context.Service.DistanceInMeters(SpatialTestContext.London, SpatialTestContext.Paris)).Within(0.01);
    }

    [Test]
    public async Task DistanceInMeters_BetweenPointAndLineUsesProjectedMeters()
    {
        var line = SpatialTestContext.Wgs84.CreateLineString([new Coordinate(-1, 0), new Coordinate(1, 0)]);
        var point = SpatialTestContext.Wgs84.CreatePoint(new Coordinate(0, 0.01));

        var meters = _context.Service.DistanceInMeters(point, line);

        await Assert.That(meters).IsBetween(1_100d, 1_115d);
    }

    [Test]
    public async Task Buffer_GeoPointProducesCounterClockwiseGeodesicCircle()
    {
        var center = SpatialTestContext.London;

        var circle = _context.Service.Buffer(center, 1_000);
        var coordinates = circle.ExteriorRing.Select(p => new Coordinate(p.Longitude, p.Latitude)).ToArray();
        var radii = circle.ExteriorRing.Select(p => _context.Service.DistanceInMeters(center, p)).ToArray();

        await Assert.That(circle.ExteriorRing.Count).IsEqualTo(65);
        await Assert.That(Orientation.IsCCW(coordinates)).IsTrue();
        await Assert.That(radii.Min()).IsEqualTo(1_000d).Within(0.01);
        await Assert.That(radii.Max()).IsEqualTo(1_000d).Within(0.01);
        await Assert.That(_context.Service.Contains(circle, SpatialTestContext.NorthOf(center, 900))).IsTrue();
        await Assert.That(_context.Service.Contains(circle, SpatialTestContext.NorthOf(center, 1_100))).IsFalse();
    }

    [Test]
    [Arguments(0d)]
    [Arguments(-1d)]
    [Arguments(double.NaN)]
    [Arguments(double.PositiveInfinity)]
    public async Task Buffer_GeoPointRejectsInvalidRadius(double radius)
    {
        var exception = Assert.Throws<ValidationException>(() => _context.Service.Buffer(SpatialTestContext.London, radius));

        await Assert.That(exception.Errors.Keys).Contains("radiusMeters");
    }

    [Test]
    public async Task Buffer_GeoPointRejectsPoleAndAntimeridian()
    {
        await Assert.That(() => _context.Service.Buffer(new GeoPoint(89.99, 0), 5_000)).Throws<ValidationException>();
        await Assert.That(() => _context.Service.Buffer(new GeoPoint(0, 179.999), 1_000)).Throws<ValidationException>();
    }

    [Test]
    public async Task Buffer_GeometryBuffersInMetersAndKeepsSrid()
    {
        var origin = SpatialTestContext.London;
        var line = new[] { origin, new GeoPoint(origin.Latitude, origin.Longitude + 0.05) }.ToLineString();
        var midpoint = new GeoPoint(origin.Latitude, origin.Longitude + 0.025);

        var buffered = _context.Service.Buffer(line, 500);

        await Assert.That(buffered is Polygon).IsTrue();
        await Assert.That(buffered.SRID).IsEqualTo(4326);
        await Assert.That(_context.Service.Contains(buffered, SpatialTestContext.NorthOf(midpoint, 400).ToPoint())).IsTrue();
        await Assert.That(_context.Service.Contains(buffered, SpatialTestContext.NorthOf(midpoint, 600).ToPoint())).IsFalse();
    }

    [Test]
    public async Task Buffer_GeometryReturnsInputSridForProjectedInput()
    {
        var mercator = _context.Transformations.Transform(SpatialTestContext.London.ToPoint(), 3857);

        var buffered = _context.Service.Buffer(mercator, 250);

        await Assert.That(buffered.SRID).IsEqualTo(3857);
        await Assert.That(buffered.Contains(mercator)).IsTrue();
    }

    [Test]
    public async Task Buffer_GeometryRejectsPolarAndNegativeInput()
    {
        var polar = new GeoPoint(85, 0).ToPoint();

        await Assert.That(() => _context.Service.Buffer(polar, 100)).Throws<ValidationException>();
        await Assert.That(() => _context.Service.Buffer(SpatialTestContext.London.ToPoint(), -1)).Throws<ValidationException>();
    }

    [Test]
    public async Task Contains_GeoPolygonHandlesInsideOutsideBoundaryAndHoles()
    {
        var polygon = new GeoPolygon(
            [new(0, 0), new(0, 10), new(10, 10), new(10, 0)],
            [[new(4, 4), new(6, 4), new(6, 6), new(4, 6)]]);

        await Assert.That(_context.Service.Contains(polygon, new GeoPoint(2, 2))).IsTrue();
        await Assert.That(_context.Service.Contains(polygon, new GeoPoint(11, 2))).IsFalse();
        await Assert.That(_context.Service.Contains(polygon, new GeoPoint(0, 5))).IsTrue();
        await Assert.That(_context.Service.Contains(polygon, new GeoPoint(5, 5))).IsFalse();
    }

    [Test]
    public async Task Contains_RejectsSelfIntersectingPolygon()
    {
        var bowtie = new GeoPolygon([new(0, 0), new(10, 10), new(0, 10), new(10, 0)]);

        var exception = Assert.Throws<ValidationException>(() => _context.Service.Contains(bowtie, new GeoPoint(1, 5)));

        await Assert.That(exception.Errors["polygon"][0]).Contains("not valid");
    }

    [Test]
    public async Task Contains_GeometryReprojectsMismatchedSrid()
    {
        var container = _context.Transformations.Transform(SpatialTestContext.Square(-1, 50, 1, 52), 3857);
        var candidate = SpatialTestContext.Square(-0.5, 51, 0.5, 51.5);

        await Assert.That(_context.Service.Contains(container, candidate)).IsTrue();
        await Assert.That(_context.Service.Contains(candidate, container)).IsFalse();
    }

    [Test]
    public async Task IntersectsAndOverlaps_FollowTopologicalSemantics()
    {
        var square = SpatialTestContext.Square(0, 0, 2, 2);
        var shifted = SpatialTestContext.Square(1, 1, 3, 3);
        var inner = SpatialTestContext.Square(0.5, 0.5, 1, 1);
        var far = SpatialTestContext.Square(10, 10, 11, 11);

        await Assert.That(_context.Service.Intersects(square, shifted)).IsTrue();
        await Assert.That(_context.Service.Intersects(square, far)).IsFalse();
        await Assert.That(_context.Service.Overlaps(square, shifted)).IsTrue();
        await Assert.That(_context.Service.Overlaps(square, inner)).IsFalse();
    }

    [Test]
    public async Task GetBoundingBox_ReturnsWgs84Envelope()
    {
        var box = _context.Service.GetBoundingBox(SpatialTestContext.Square(-1, 50, 1, 52));

        await Assert.That(box).IsEqualTo(new BoundingBox(50, -1, 52, 1));
    }

    [Test]
    public async Task Validate_ReportsEachInvalidCondition()
    {
        var bowtie = SpatialTestContext.Wgs84.CreatePolygon(
            [new Coordinate(0, 0), new Coordinate(10, 10), new Coordinate(10, 0), new Coordinate(0, 10), new Coordinate(0, 0)]);
        var unknownSrid = new GeometryFactory(new PrecisionModel(), 999_999).CreatePoint(new Coordinate(1, 1));
        var outOfRange = SpatialTestContext.Wgs84.CreatePoint(new Coordinate(181, 0));

        await Assert.That(_context.Service.Validate(null).Errors).Contains("Geometry is required.");
        await Assert.That(_context.Service.Validate(SpatialTestContext.Wgs84.CreatePolygon()).IsValid).IsFalse();
        await Assert.That(_context.Service.Validate(bowtie).IsValid).IsFalse();
        await Assert.That(_context.Service.Validate(unknownSrid).Errors[0]).Contains("SRID 999999");
        await Assert.That(_context.Service.Validate(outOfRange).IsValid).IsFalse();
        await Assert.That(_context.Service.Validate(SpatialTestContext.Square(0, 0, 1, 1)).IsValid).IsTrue();
    }

    [Test]
    public async Task Operations_RejectNullAndEmptyGeometry()
    {
        var empty = SpatialTestContext.Wgs84.CreatePoint();

        await Assert.That(() => _context.Service.DistanceInMeters((GeoPoint)null!, SpatialTestContext.London)).Throws<ArgumentNullException>();
        await Assert.That(() => _context.Service.Intersects(null!, empty)).Throws<ArgumentNullException>();
        await Assert.That(() => _context.Service.Intersects(empty, empty)).Throws<ValidationException>();
    }
}
