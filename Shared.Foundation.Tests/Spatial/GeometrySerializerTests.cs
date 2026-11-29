using NetTopologySuite.Geometries;
using Shared.Foundation.Common.Exceptions;

namespace Shared.Foundation.Tests.Spatial;

public sealed class GeometrySerializerTests
{
    private readonly SpatialTestContext _context = SpatialTestContext.Create();

    [Test]
    [Arguments("POINT (-0.1278 51.5074)")]
    [Arguments("LINESTRING (0 0, 1 1, 2 1)")]
    [Arguments("POLYGON ((0 0, 10 0, 10 10, 0 10, 0 0), (2 2, 2 4, 4 4, 4 2, 2 2))")]
    [Arguments("MULTIPOLYGON (((0 0, 1 0, 1 1, 0 0)), ((5 5, 6 5, 6 6, 5 5)))")]
    public async Task Wkt_RoundTripsAndDefaultsToWgs84(string wkt)
    {
        var geometry = _context.Serializer.FromWkt(wkt);

        await Assert.That(geometry.SRID).IsEqualTo(4326);
        await Assert.That(_context.Serializer.ToWkt(geometry)).IsEqualTo(wkt);
    }

    [Test]
    public async Task FromWkt_AssignsRequestedSrid()
    {
        var geometry = _context.Serializer.FromWkt("POINT (1000 2000)", 3857);

        await Assert.That(geometry.SRID).IsEqualTo(3857);
    }

    [Test]
    public async Task FromWkt_ReadsEmptyGeometry()
    {
        var geometry = _context.Serializer.FromWkt("POINT EMPTY");

        await Assert.That(geometry.IsEmpty).IsTrue();
        await Assert.That(_context.Service.Validate(geometry).IsValid).IsFalse();
    }

    [Test]
    [Arguments("")]
    [Arguments("   ")]
    [Arguments("NOT WKT")]
    [Arguments("POINT (1)")]
    [Arguments("POLYGON ((0 0, 1 0, 1 1))")]
    public async Task FromWkt_RejectsInvalidText(string wkt)
    {
        var exception = Assert.Throws<ValidationException>(() => _context.Serializer.FromWkt(wkt));

        await Assert.That(exception.Errors.Keys).Contains("wkt");
    }

    [Test]
    [Arguments("POINT (-0.1278 51.5074)")]
    [Arguments("LINESTRING (0 0, 1 1, 2 1)")]
    [Arguments("POLYGON ((0 0, 10 0, 10 10, 0 10, 0 0), (2 2, 2 4, 4 4, 4 2, 2 2))")]
    [Arguments("MULTIPOLYGON (((0 0, 1 0, 1 1, 0 0)), ((5 5, 6 5, 6 6, 5 5)))")]
    public async Task GeoJson_RoundTrips(string wkt)
    {
        var geometry = _context.Serializer.FromWkt(wkt);

        var restored = _context.Serializer.FromGeoJson(_context.Serializer.ToGeoJson(geometry));

        await Assert.That(restored.SRID).IsEqualTo(4326);
        await Assert.That(restored.EqualsExact(geometry)).IsTrue();
    }

    [Test]
    public async Task ToGeoJson_WritesRfc7946Point()
    {
        var json = _context.Serializer.ToGeoJson(_context.Serializer.FromWkt("POINT (-0.1278 51.5074)"));

        await Assert.That(json).IsEqualTo("{\"type\":\"Point\",\"coordinates\":[-0.1278,51.5074]}");
    }

    [Test]
    public async Task ToGeoJson_RejectsNonWgs84Geometry()
    {
        var mercator = _context.Serializer.FromWkt("POINT (1000 2000)", 3857);

        var exception = Assert.Throws<ValidationException>(() => _context.Serializer.ToGeoJson(mercator));

        await Assert.That(exception.Errors.Keys).Contains("geometry");
    }

    [Test]
    [Arguments("")]
    [Arguments("not json")]
    [Arguments("null")]
    [Arguments("[0,0]")]
    [Arguments("{\"type\":\"Point\",\"coordinates\":\"x\"}")]
    [Arguments("{\"type\":\"Circle\",\"coordinates\":[0,0]}")]
    public async Task FromGeoJson_RejectsInvalidDocuments(string geoJson)
    {
        var exception = Assert.Throws<ValidationException>(() => _context.Serializer.FromGeoJson(geoJson));

        await Assert.That(exception.Errors.Keys).Contains("geoJson");
    }

    [Test]
    public async Task FromGeoJson_ReadsMissingCoordinatesAsEmptyGeometryThatFailsValidation()
    {
        var geometry = _context.Serializer.FromGeoJson("{\"type\":\"Point\"}");

        await Assert.That(geometry.IsEmpty).IsTrue();
        await Assert.That(_context.Service.Validate(geometry).Errors).Contains("Geometry must not be empty.");
    }

    [Test]
    public async Task Serializer_RejectsNullGeometry()
    {
        await Assert.That(() => _context.Serializer.ToWkt(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => _context.Serializer.ToGeoJson(null!)).Throws<ArgumentNullException>();
    }

    [Test]
    public async Task FromGeoJson_ReturnsGeometryOfDeclaredType()
    {
        var geometry = _context.Serializer.FromGeoJson("{\"type\":\"LineString\",\"coordinates\":[[0,0],[1,1]]}");

        await Assert.That(geometry is LineString).IsTrue();
    }
}
