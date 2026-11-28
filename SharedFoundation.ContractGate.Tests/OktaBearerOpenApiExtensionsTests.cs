using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;
using Shared.Foundation.Extensions;
using Swashbuckle.AspNetCore.Swagger;

namespace SharedFoundation.ContractGate.Tests;

/// <summary>
/// The OpenAPI document declares the Okta Bearer requirement at its root and marks exactly the
/// endpoints ASP.NET Core serves anonymously with <c>security: [{}]</c>. Security scanners
/// (Checkov CKV_OPENAPI_4/5) read these fields; consumers read them to know what to send.
/// </summary>
public class OktaBearerOpenApiExtensionsTests
{
    [Test]
    public async Task Document_RequiresTheOktaBearerSchemeAtTheRoot()
    {
        var document = await GenerateDocument();

        var scheme = document["components"]!["securitySchemes"]![OktaBearerOpenApiExtensions.SchemeName]!;
        await Assert.That(scheme["type"]!.GetValue<string>()).IsEqualTo("http");
        await Assert.That(scheme["scheme"]!.GetValue<string>()).IsEqualTo("bearer");
        await Assert.That(scheme["bearerFormat"]!.GetValue<string>()).IsEqualTo("JWT");
        await Assert.That(document["security"]!.ToJsonString())
            .IsEqualTo($$"""[{"{{OktaBearerOpenApiExtensions.SchemeName}}":[]}]""");
    }

    [Test]
    public async Task Document_MarksExactlyTheAnonymousEndpointsAsRequiringNoAuthentication()
    {
        var document = await GenerateDocument();

        var security = document["paths"]!.AsObject()
            .SelectMany(path => path.Value!.AsObject().Select(method =>
                (Operation: $"{method.Key.ToUpperInvariant()} {path.Key}", Security: method.Value!["security"]?.ToJsonString())))
            .ToDictionary(o => o.Operation, o => o.Security);

        await Assert.That(security).IsEquivalentTo(new Dictionary<string, string?>
        {
            ["GET /okta-openapi-tests/secured"] = null,
            ["GET /okta-openapi-tests/secured/open"] = "[{}]",
            ["GET /okta-openapi-tests/public"] = "[{}]",
        });
    }

    private static async Task<JsonNode> GenerateDocument()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddControllers()
            .ConfigureApplicationPartManager(manager => manager.ApplicationParts.Clear())
            .AddApplicationPart(typeof(OktaOpenApiSecuredController).Assembly);
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen(options => options.AddSharedFoundationOktaSecurity());
        await using var app = builder.Build();

        var document = app.Services.GetRequiredService<ISwaggerProvider>().GetSwagger("v1");
        using var writer = new StringWriter();
        document.SerializeAsV3(new OpenApiJsonWriter(writer));
        return JsonNode.Parse(writer.ToString())!;
    }
}

[ApiController]
[Authorize]
[Route("okta-openapi-tests/secured")]
public sealed class OktaOpenApiSecuredController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok();

    [HttpGet("open")]
    [AllowAnonymous]
    public IActionResult Open() => Ok();
}

[ApiController]
[Route("okta-openapi-tests/public")]
public sealed class OktaOpenApiPublicController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok();
}
