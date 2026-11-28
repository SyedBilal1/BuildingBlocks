using System.Text.Json;
using NetTopologySuite.Features;
using NetTopologySuite.IO.Converters;
using Shared.Foundation.Domain.ValueObjects.Spatial;
using Shared.Foundation.Infrastructure.Spatial.Json;

namespace Shared.Foundation.Tests.Spatial;

public sealed class SpatialJsonConverterTests
{
    private static readonly JsonSerializerOptions Options =
        new JsonSerializerOptions(JsonSerializerDefaults.Web).AddSpatialConverters();

    [Test]
    public async Task GeoPoint_SerializesAsGeoJsonPointAndRoundTrips()
    {
        var json = JsonSerializer.Serialize(new GeoPoint(51.5074, -0.1278), Options);

        await Assert.That(json).IsEqualTo("{\"type\":\"Point\",\"coordinates\":[-0.1278,51.5074]}");
        await Assert.That(JsonSerializer.Deserialize<GeoPoint>(json, Options)).IsEqualTo(new GeoPoint(51.5074, -0.1278));
    }

    [Test]
    [Arguments("{\"type\":\"Point\",\"coordinates\":[200,10]}")]
    [Arguments("{\"type\":\"Point\",\"coordinates\":[10,-95]}")]
    [Arguments("{\"type\":\"LineString\",\"coordinates\":[[0,0],[1,1]]}")]
    [Arguments("{\"type\":\"Point\",\"coordinates\":\"north\"}")]
    [Arguments("{\"type\":\"Circle\",\"coordinates\":[0,0]}")]
    public async Task GeoPoint_RejectsInvalidGeoJson(string json)
    {
        await Assert.That(() => JsonSerializer.Deserialize<GeoPoint>(json, Options)).Throws<JsonException>();
    }

    [Test]
    public async Task GeoPolygon_RoundTripsWithHoleAndWritesCounterClockwiseShell()
    {
        var polygon = new GeoPolygon(
            [new(0, 0), new(2, 0), new(2, 2), new(0, 2)],
            [[new(0.5, 0.5), new(0.5, 1.5), new(1.5, 1.5), new(1.5, 0.5)]]);

        var json = JsonSerializer.Serialize(polygon, Options);
        var restored = JsonSerializer.Deserialize<GeoPolygon>(json, Options);
        using var document = JsonDocument.Parse(json);
        var shell = document.RootElement.GetProperty("coordinates")[0];

        await Assert.That(document.RootElement.GetProperty("type").GetString()).IsEqualTo("Polygon");
        await Assert.That(shell[1][0].GetDouble()).IsEqualTo(2d);
        await Assert.That(restored!.Holes.Count).IsEqualTo(1);
        await Assert.That(restored.ExteriorRing.ToHashSet().SetEquals(polygon.ExteriorRing)).IsTrue();
    }

    [Test]
    public async Task BoundingBox_UsesRfc7946BboxArray()
    {
        var box = new BoundingBox(2, -1, 4, 3);

        var json = JsonSerializer.Serialize(box, Options);

        await Assert.That(json).IsEqualTo("[-1,2,3,4]");
        await Assert.That(JsonSerializer.Deserialize<BoundingBox>(json, Options)).IsEqualTo(box);
    }

    [Test]
    [Arguments("[1,2,3]")]
    [Arguments("[1,2,3,4,5]")]
    [Arguments("[\"a\",2,3,4]")]
    [Arguments("{\"minLatitude\":1}")]
    [Arguments("[0,10,1,5]")]
    public async Task BoundingBox_RejectsMalformedArrays(string json)
    {
        await Assert.That(() => JsonSerializer.Deserialize<BoundingBox>(json, Options)).Throws<JsonException>();
    }

    [Test]
    public async Task Dto_RoundTripsSpatialProperties()
    {
        var dto = new SiteDto("Depot", SpatialTestContext.London, new BoundingBox(51, -1, 52, 1));

        var restored = JsonSerializer.Deserialize<SiteDto>(JsonSerializer.Serialize(dto, Options), Options);

        await Assert.That(restored).IsEqualTo(dto);
    }

    [Test]
    public async Task Feature_RoundTripsGeometryAndProperties()
    {
        const string json = "{\"type\":\"FeatureCollection\",\"features\":[{\"type\":\"Feature\",\"geometry\":{\"type\":\"Point\",\"coordinates\":[1,2]},\"properties\":{\"name\":\"depot\"}}]}";

        var collection = JsonSerializer.Deserialize<FeatureCollection>(json, Options);
        var feature = collection![0];

        await Assert.That(collection.Count).IsEqualTo(1);
        await Assert.That(feature.Geometry.SRID).IsEqualTo(4326);
        await Assert.That(feature.Geometry.Coordinate.Y).IsEqualTo(2d);
        await Assert.That(feature.Attributes["name"]?.ToString()).IsEqualTo("depot");
        await Assert.That(JsonSerializer.Serialize(collection, Options)).Contains("\"depot\"");
    }

    [Test]
    public async Task AddSpatialConverters_IsIdempotent()
    {
        var options = new JsonSerializerOptions().AddSpatialConverters().AddSpatialConverters();

        await Assert.That(options.Converters.Count).IsEqualTo(4);
        await Assert.That(options.Converters.OfType<GeoJsonConverterFactory>().Count()).IsEqualTo(1);
    }

    private sealed record SiteDto(string Name, GeoPoint Location, BoundingBox Extent);
}
