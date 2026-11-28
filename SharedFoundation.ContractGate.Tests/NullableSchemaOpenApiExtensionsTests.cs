using System.Reflection;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.OpenApi;
using Shared.Foundation.Extensions;
using Swashbuckle.AspNetCore.Swagger;

namespace SharedFoundation.ContractGate.Tests;

/// <summary>
/// The services export their contract under <c>ASPNETCORE_ENVIRONMENT=Production</c>, so the
/// document is generated here in a Production host with the real Swashbuckle generator.
/// </summary>
public class NullableSchemaOpenApiExtensionsTests
{
    private static readonly string[] NonNullable = ["name", "child", "count", "rate", "isActive", "asOf", "kind"];
    private static readonly string[] Nullable = ["note", "optionalChild", "limit"];

    [Test]
    public async Task NonNullablePropertiesAreRequired()
    {
        var document = await GenerateDocument();

        var schema = document["components"]!["schemas"]![nameof(NullableSampleModel)]!;
        var required = schema["required"]?.AsArray().Select(name => name!.GetValue<string>()).ToArray() ?? [];
        var properties = schema["properties"]!.AsObject();

        using (Assert.Multiple())
        {
            foreach (var name in NonNullable)
            {
                await Assert.That(required).Contains(name).Because($"{name} is non-nullable");
                await Assert.That(IsNullable(properties[name]!)).IsFalse().Because($"{name} is non-nullable");
            }

            foreach (var name in Nullable)
            {
                await Assert.That(required).DoesNotContain(name).Because($"{name} is nullable");
                await Assert.That(IsNullable(properties[name]!)).IsTrue().Because($"{name} is nullable");
            }
        }
    }

    // OpenAPI 3.0 has no null type; a nullable $ref is written as allOf with nullable: true.
    private static bool IsNullable(JsonNode property) => property["nullable"]?.GetValue<bool>() ?? false;

    private static async Task<JsonNode> GenerateDocument()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = Environments.Production });
        builder.Services.AddControllers()
            .ConfigureApplicationPartManager(manager =>
            {
                manager.ApplicationParts.Clear();
                manager.FeatureProviders.Add(new SampleControllerProvider());
            });
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen(options => options.AddSharedFoundationNullableSchemas());
        await using var app = builder.Build();

        await Assert.That(app.Environment.IsProduction()).IsTrue();

        var document = app.Services.GetRequiredService<ISwaggerProvider>().GetSwagger("v1");
        using var writer = new StringWriter();
        document.SerializeAsV3(new OpenApiJsonWriter(writer));
        return JsonNode.Parse(writer.ToString())!;
    }

    // Nested, so the other tests' assembly-wide controller discovery does not pick it up.
    [ApiController]
    [Route("nullable-schema-tests")]
    public sealed class NullableSampleController : ControllerBase
    {
        [HttpGet]
        public ActionResult<NullableSampleModel> Get() => new NullableSampleModel();
    }

    private sealed class SampleControllerProvider : IApplicationFeatureProvider<ControllerFeature>
    {
        public void PopulateFeature(IEnumerable<ApplicationPart> parts, ControllerFeature feature) =>
            feature.Controllers.Add(typeof(NullableSampleController).GetTypeInfo());
    }
}

public enum NullableSampleKind
{
    First,
    Second,
}

public sealed class NullableSampleModel
{
    public string Name { get; set; } = string.Empty;

    public string? Note { get; set; }

    public NullableSampleChild Child { get; set; } = new();

    public NullableSampleChild? OptionalChild { get; set; }

    public int Count { get; set; }

    public decimal Rate { get; set; }

    public bool IsActive { get; set; }

    public DateTime AsOf { get; set; }

    public int? Limit { get; set; }

    public NullableSampleKind Kind { get; set; }
}

public sealed class NullableSampleChild
{
    public int Value { get; set; }
}
