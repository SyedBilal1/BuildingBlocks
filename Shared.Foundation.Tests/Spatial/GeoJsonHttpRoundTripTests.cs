using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NetTopologySuite.Features;
using Shared.Foundation.Application.Interfaces.Spatial;
using Shared.Foundation.Domain.ValueObjects.Spatial;
using Shared.Foundation.Extensions;
using Shared.Foundation.Infrastructure.Spatial.Json;

namespace Shared.Foundation.Tests.Spatial;

public sealed class GeoJsonHttpRoundTripTests
{
    private static readonly JsonSerializerOptions ClientOptions =
        new JsonSerializerOptions(JsonSerializerDefaults.Web).AddSpatialConverters();

    [Test]
    public async Task MinimalApi_RoundTripsSpatialValueObjectsAsGeoJson()
    {
        await using var app = await StartAppAsync();
        const string body = """
            {
              "name": "Central Depot",
              "location": { "type": "Point", "coordinates": [-0.1278, 51.5074] },
              "boundary": { "type": "Polygon", "coordinates": [[[-0.14, 51.50], [-0.12, 51.50], [-0.12, 51.51], [-0.14, 51.51], [-0.14, 51.50]]] },
              "extent": [-0.14, 51.50, -0.12, 51.51]
            }
            """;

        using var response = await app.GetTestClient().PostAsync("/sites/echo", Json(body));
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var site = document.RootElement.Deserialize<SiteRequest>(ClientOptions);

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(document.RootElement.GetProperty("location").GetProperty("type").GetString()).IsEqualTo("Point");
        await Assert.That(document.RootElement.GetProperty("extent").GetArrayLength()).IsEqualTo(4);
        await Assert.That(site!.Location).IsEqualTo(new GeoPoint(51.5074, -0.1278));
        await Assert.That(site.Extent).IsEqualTo(new BoundingBox(51.50, -0.14, 51.51, -0.12));
        await Assert.That(site.Boundary.ExteriorRing.Count).IsEqualTo(5);
    }

    [Test]
    public async Task MinimalApi_BuffersRequestedPointWithSpatialService()
    {
        await using var app = await StartAppAsync();

        using var response = await app.GetTestClient().PostAsJsonAsync(
            "/geometry/buffer",
            new BufferRequest(new GeoPoint(51.5074, -0.1278), 250),
            ClientOptions);
        var circle = await response.Content.ReadFromJsonAsync<GeoPolygon>(ClientOptions);
        var spatial = app.Services.GetRequiredService<ISpatialService>();

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(circle!.ExteriorRing.Count).IsEqualTo(65);
        await Assert.That(circle.ExteriorRing.All(p => Math.Abs(spatial.DistanceInMeters(new GeoPoint(51.5074, -0.1278), p) - 250) < 0.01)).IsTrue();
    }

    [Test]
    [Arguments("""{"name":"x","location":{"type":"Point","coordinates":[0,95]},"boundary":{"type":"Polygon","coordinates":[[[0,0],[1,0],[1,1],[0,0]]]},"extent":[0,0,1,1]}""")]
    [Arguments("""{"name":"x","location":{"type":"Point","coordinates":[0,0]},"boundary":{"type":"Polygon","coordinates":[[[0,0],[1,0],[1,1],[0,0]]]},"extent":[1,0,0,1]}""")]
    [Arguments("""{"name":"x","location":{"type":"LineString","coordinates":[[0,0],[1,1]]},"boundary":{"type":"Polygon","coordinates":[[[0,0],[1,0],[1,1],[0,0]]]},"extent":[0,0,1,1]}""")]
    public async Task MinimalApi_RejectsInvalidGeoJsonWithBadRequest(string body)
    {
        await using var app = await StartAppAsync();

        using var response = await app.GetTestClient().PostAsync("/sites/echo", Json(body));

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task MinimalApi_RoundTripsFeatures()
    {
        await using var app = await StartAppAsync();
        const string body = """{"type":"Feature","geometry":{"type":"Point","coordinates":[2.3522,48.8566]},"properties":{"name":"office"}}""";

        using var response = await app.GetTestClient().PostAsync("/features/echo", Json(body));
        var feature = await response.Content.ReadFromJsonAsync<IFeature>(ClientOptions);

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(feature!.Geometry.Coordinate.X).IsEqualTo(2.3522);
        await Assert.That(feature.Attributes["name"]?.ToString()).IsEqualTo("office");
    }

    private static async Task<WebApplication> StartAppAsync()
    {
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { EnvironmentName = Environments.Production });
        builder.WebHost.UseTestServer();
        builder.Services.AddBuildingBlocksSpatial(builder.Configuration);

        var app = builder.Build();
        app.MapPost("/sites/echo", (SiteRequest site) => TypedResults.Ok(site));
        app.MapPost("/geometry/buffer", (BufferRequest request, ISpatialService spatial) =>
            TypedResults.Ok(spatial.Buffer(request.Center, request.RadiusMeters)));
        app.MapPost("/features/echo", (IFeature feature) => TypedResults.Ok(feature));

        await app.StartAsync();
        return app;
    }

    private static StringContent Json(string body) => new(body, Encoding.UTF8, "application/json");

    public sealed record SiteRequest(string Name, GeoPoint Location, GeoPolygon Boundary, BoundingBox Extent);

    public sealed record BufferRequest(GeoPoint Center, double RadiusMeters);
}
