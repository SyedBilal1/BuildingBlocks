using NetTopologySuite.Geometries;
using ProjNet.CoordinateSystems;
using Shared.Foundation.Common.Exceptions;
using Shared.Foundation.Common.Extensions;

namespace Shared.Foundation.Tests.Spatial;

public sealed class CoordinateTransformationTests
{
    private readonly SpatialTestContext _context = SpatialTestContext.Create();

    [Test]
    [Arguments(0d, 0d, 0d, 0d)]
    [Arguments(180d, 0d, 20_037_508.342789244, 0d)]
    [Arguments(-180d, 0d, -20_037_508.342789244, 0d)]
    public async Task Transform_Wgs84ToWebMercatorMatchesKnownValues(double longitude, double latitude, double x, double y)
    {
        var point = SpatialTestContext.Wgs84.CreatePoint(new Coordinate(longitude, latitude));

        var projected = _context.Transformations.Transform(point, 3857);

        await Assert.That(projected.SRID).IsEqualTo(3857);
        await Assert.That(projected.X).IsEqualTo(x).Within(0.01);
        await Assert.That(projected.Y).IsEqualTo(y).Within(0.01);
    }

    [Test]
    public async Task Transform_RoundTripsThroughWebMercator()
    {
        var original = SpatialTestContext.London.ToPoint();

        var restored = _context.Transformations.Transform(_context.Transformations.Transform(original, 3857), 4326);

        await Assert.That(restored.X).IsEqualTo(original.X).Within(1e-9);
        await Assert.That(restored.Y).IsEqualTo(original.Y).Within(1e-9);
        await Assert.That(ReferenceEquals(restored, original)).IsFalse();
    }

    [Test]
    public async Task Transform_ProjectsUtmCentralMeridianToFalseEasting()
    {
        var point = SpatialTestContext.Wgs84.CreatePoint(new Coordinate(3, 0));

        var utm = _context.Transformations.Transform(point, 32631);

        await Assert.That(utm.X).IsEqualTo(500_000d).Within(0.001);
        await Assert.That(utm.Y).IsEqualTo(0d).Within(0.001);
    }

    [Test]
    public async Task Transform_ReturnsSameInstanceForSameSrid()
    {
        var point = SpatialTestContext.London.ToPoint();

        await Assert.That(ReferenceEquals(_context.Transformations.Transform(point, 4326), point)).IsTrue();
    }

    [Test]
    [Arguments(4326, true)]
    [Arguments(3857, true)]
    [Arguments(32601, true)]
    [Arguments(32760, true)]
    [Arguments(32600, false)]
    [Arguments(32661, false)]
    [Arguments(999, false)]
    public async Task IsRegistered_KnowsBuiltInCoordinateSystems(int srid, bool expected)
    {
        await Assert.That(_context.Transformations.IsRegistered(srid)).IsEqualTo(expected);
    }

    [Test]
    public async Task Transform_SupportsConfiguredCoordinateSystems()
    {
        const int customSrid = 990_033;
        var context = SpatialTestContext.Create(options =>
            options.CoordinateSystems[customSrid] = ProjectedCoordinateSystem.WGS84_UTM(33, true).WKT);
        var point = SpatialTestContext.Wgs84.CreatePoint(new Coordinate(15, 45));

        var custom = context.Transformations.Transform(point, customSrid);
        var builtIn = context.Transformations.Transform(point, 32633);

        await Assert.That(context.Transformations.IsRegistered(customSrid)).IsTrue();
        await Assert.That(custom.SRID).IsEqualTo(customSrid);
        await Assert.That(custom.X).IsEqualTo(builtIn.X).Within(0.001);
        await Assert.That(custom.Y).IsEqualTo(builtIn.Y).Within(0.001);
    }

    [Test]
    public async Task Transform_RejectsUnregisteredSrid()
    {
        var exception = Assert.Throws<ValidationException>(() => _context.Transformations.Transform(SpatialTestContext.London.ToPoint(), 999));

        await Assert.That(exception.Errors["srid"][0]).Contains("SRID 999");
    }
}
