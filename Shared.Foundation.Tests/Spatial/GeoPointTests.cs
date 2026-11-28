using Shared.Foundation.Common.Exceptions;
using Shared.Foundation.Domain.ValueObjects.Spatial;

namespace Shared.Foundation.Tests.Spatial;

public sealed class GeoPointTests
{
    [Test]
    [Arguments(-90d, -180d)]
    [Arguments(90d, 180d)]
    [Arguments(0d, 0d)]
    [Arguments(51.5074, -0.1278)]
    public async Task Constructor_AcceptsCoordinatesWithinWgs84Bounds(double latitude, double longitude)
    {
        var point = new GeoPoint(latitude, longitude);

        await Assert.That(point.Latitude).IsEqualTo(latitude);
        await Assert.That(point.Longitude).IsEqualTo(longitude);
        await Assert.That(point.Srid).IsEqualTo(4326);
    }

    [Test]
    [Arguments(90.0001)]
    [Arguments(-90.0001)]
    [Arguments(double.NaN)]
    [Arguments(double.PositiveInfinity)]
    [Arguments(double.NegativeInfinity)]
    public async Task Constructor_RejectsInvalidLatitude(double latitude)
    {
        var exception = Assert.Throws<ValidationException>(() => new GeoPoint(latitude, 0));

        await Assert.That(exception.Errors.Keys).Contains("latitude");
    }

    [Test]
    [Arguments(180.0001)]
    [Arguments(-180.0001)]
    [Arguments(double.NaN)]
    [Arguments(double.PositiveInfinity)]
    public async Task Constructor_RejectsInvalidLongitude(double longitude)
    {
        var exception = Assert.Throws<ValidationException>(() => new GeoPoint(0, longitude));

        await Assert.That(exception.Errors.Keys).Contains("longitude");
    }

    [Test]
    public async Task TryCreate_ReportsValidity()
    {
        var created = GeoPoint.TryCreate(10, 20, out var valid);
        var rejected = GeoPoint.TryCreate(91, 20, out var invalid);

        await Assert.That(created).IsTrue();
        await Assert.That(valid).IsEqualTo(new GeoPoint(10, 20));
        await Assert.That(rejected).IsFalse();
        await Assert.That(invalid).IsNull();
    }

    [Test]
    public async Task Equality_ComparesLatitudeAndLongitude()
    {
        await Assert.That(new GeoPoint(1, 2) == new GeoPoint(1, 2)).IsTrue();
        await Assert.That(new GeoPoint(1, 2) != new GeoPoint(2, 1)).IsTrue();
        await Assert.That(new GeoPoint(1, 2).GetHashCode()).IsEqualTo(new GeoPoint(1, 2).GetHashCode());
    }
}
