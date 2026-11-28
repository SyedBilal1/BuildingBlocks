using System.Net;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.OpenApi;
using Shared.Foundation.Common.Middleware;
using Shared.Foundation.Extensions;
using Swashbuckle.AspNetCore.Swagger;
using SharedFoundation.ContractGate.Configuration;
using SharedFoundation.ContractGate.Extensions;

namespace SharedFoundation.ContractGate.Tests;

/// <summary>
/// Verifies fail-closed environment isolation, negative scenarios, configuration toggles,
/// and preservation of Shared.Foundation Okta authentication/authorization behavior.
/// </summary>
public class ContractGateEnvironmentIsolationTests
{
    [Test]
    [Arguments("Development")]
    [Arguments("development")]
    [Arguments("dev")]
    [Arguments("DEV")]
    public async Task AddSharedFoundationContractGate_AllowsDevelopmentEnvironments(string environmentName)
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().Build();
        var environment = new TestHostEnvironment(environmentName);

        services.AddSharedFoundationContractGate(configuration, environment);
        await using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<ContractGateOptions>>().Value;
        await Assert.That(options.EnableTraceContext).IsTrue();
        await Assert.That(options.EnableOktaOpenApiSecurity).IsTrue();
        await Assert.That(options.EnforceEnvironmentGuard).IsTrue();
    }

    [Test]
    [Arguments("QA")]
    [Arguments("qa")]
    [Arguments("UAT")]
    [Arguments("uat")]
    [Arguments("Production")]
    [Arguments("prod")]
    [Arguments("Staging")]
    [Arguments("")]
    [Arguments("   ")]
    [Arguments("UnknownEnv")]
    public async Task AddSharedFoundationContractGate_ThrowsInNonDevelopmentEnvironments(string environmentName)
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().Build();
        var environment = new TestHostEnvironment(environmentName);

        var exception = Assert.Throws<InvalidOperationException>(() =>
            services.AddSharedFoundationContractGate(configuration, environment));

        await Assert.That(exception.Message).Contains("restricted to Development");
    }

    [Test]
    [Arguments("qa")]
    [Arguments("uat")]
    [Arguments("prod")]
    public async Task AddSharedFoundationContractGate_ThrowsWhenConfiguredEnvironmentIsNonDevelopmentEvenIfHostSaysDevelopment(string configuredEnvironment)
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Environment"] = configuredEnvironment,
            })
            .Build();
        var environment = new TestHostEnvironment(Environments.Development);

        var exception = Assert.Throws<InvalidOperationException>(() =>
            services.AddSharedFoundationContractGate(configuration, environment));

        await Assert.That(exception.Message).Contains(configuredEnvironment);
    }

    [Test]
    [Arguments("QA")]
    [Arguments("UAT")]
    [Arguments("Production")]
    [Arguments("prod")]
    public async Task UseSharedFoundationContractGate_ThrowsWhenAccidentalRegistrationAttemptedOutsideDevelopment(string environmentName)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        await using var provider = services.BuildServiceProvider();
        var app = new ApplicationBuilder(provider);
        var environment = new TestHostEnvironment(environmentName);

        var exception = Assert.Throws<InvalidOperationException>(() =>
            app.UseSharedFoundationContractGate(environment));

        await Assert.That(exception.Message).Contains("restricted to Development");
    }

    [Test]
    public async Task MissingDevelopmentConfiguration_UsesSafeDefaultsInDevelopment()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Environment.EnvironmentName = Environments.Development;
        builder.WebHost.UseTestServer();

        builder.Services.AddControllers()
            .ConfigureApplicationPartManager(manager => manager.ApplicationParts.Clear())
            .AddApplicationPart(typeof(OktaOpenApiSecuredController).Assembly);
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen();
        builder.Services.AddSharedFoundationContractGate(builder.Configuration, builder.Environment);

        await using var app = builder.Build();
        app.UseSharedFoundationContractGate(app.Environment);
        app.MapControllers();
        await app.StartAsync();

        var swagger = app.Services.GetRequiredService<ISwaggerProvider>().GetSwagger("v1");
        using var writer = new StringWriter();
        swagger.SerializeAsV3(new OpenApiJsonWriter(writer));
        var document = JsonNode.Parse(writer.ToString())!;

        await Assert.That(document["components"]!["securitySchemes"]![OktaBearerOpenApiExtensions.SchemeName]).IsNotNull();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/okta-openapi-tests/public");
        request.Headers.TryAddWithoutValidation("traceparent", "00-8f959a14d5a523c3d038312ddb1b7a9b-00f067aa0ba902b7-01");
        var response = await app.GetTestClient().SendAsync(request);

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(response.Headers.GetValues(TraceContextMiddleware.TraceIdHeader).Single())
            .IsEqualTo("8f959a14d5a523c3d038312ddb1b7a9b");

        await app.StopAsync();
    }

    [Test]
    public async Task DisabledOptions_SkipTraceMiddlewareAndOpenApiSecurityInDevelopment()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Environment.EnvironmentName = Environments.Development;
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ContractGate:EnableTraceContext"] = "false",
            ["ContractGate:EnableOktaOpenApiSecurity"] = "false",
        });
        builder.WebHost.UseTestServer();

        builder.Services.AddControllers()
            .ConfigureApplicationPartManager(manager => manager.ApplicationParts.Clear())
            .AddApplicationPart(typeof(OktaOpenApiSecuredController).Assembly);
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen();
        builder.Services.AddSharedFoundationContractGate(builder.Configuration, builder.Environment);

        await using var app = builder.Build();
        app.UseSharedFoundationContractGate(app.Environment);
        app.MapControllers();
        await app.StartAsync();

        var swagger = app.Services.GetRequiredService<ISwaggerProvider>().GetSwagger("v1");
        using var writer = new StringWriter();
        swagger.SerializeAsV3(new OpenApiJsonWriter(writer));
        var document = JsonNode.Parse(writer.ToString())!;

        await Assert.That(document["components"]?["securitySchemes"]?[OktaBearerOpenApiExtensions.SchemeName]).IsNull();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/okta-openapi-tests/public");
        var response = await app.GetTestClient().SendAsync(request);

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(response.Headers.Contains(TraceContextMiddleware.TraceIdHeader)).IsFalse();

        await app.StopAsync();
    }

    [Test]
    public async Task OktaAuthentication_RemainsIntactAndNeverBypassedWhenDevelopmentExtensionIsEnabled()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Environment.EnvironmentName = Environments.Development;
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Okta:Issuer"] = "https://example.okta.com/oauth2/default",
            ["Okta:Audience"] = "api://default",
            ["Okta:Scopes:read"] = "Read access",
        });
        builder.WebHost.UseTestServer();

        builder.Services.AddControllers()
            .ConfigureApplicationPartManager(manager => manager.ApplicationParts.Clear())
            .AddApplicationPart(typeof(OktaOpenApiSecuredController).Assembly);
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen();
        builder.Services.AddOktaAuthenticationAndAuthorization(builder.Configuration);
        builder.Services.AddSharedFoundationExceptionHandling(builder.Configuration);
        builder.Services.AddSharedFoundationContractGate(builder.Configuration, builder.Environment);

        await using var app = builder.Build();
        app.UseSharedFoundationContractGate(app.Environment);
        app.UseSharedFoundationExceptionHandling();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        await app.StartAsync();

        var client = app.GetTestClient();

        // Secured endpoint without Bearer token must still return 401 Unauthorized (never bypassed)
        using var securedRequest = new HttpRequestMessage(HttpMethod.Get, "/okta-openapi-tests/secured");
        securedRequest.Headers.TryAddWithoutValidation("traceparent", "00-8f959a14d5a523c3d038312ddb1b7a9b-00f067aa0ba902b7-01");
        var securedResponse = await client.SendAsync(securedRequest);

        await Assert.That(securedResponse.StatusCode).IsEqualTo(HttpStatusCode.Unauthorized);
        await Assert.That(securedResponse.Headers.GetValues(TraceContextMiddleware.TraceIdHeader).Single())
            .IsEqualTo("8f959a14d5a523c3d038312ddb1b7a9b");

        // [AllowAnonymous] endpoint remains accessible
        var openResponse = await client.GetAsync("/okta-openapi-tests/secured/open");
        await Assert.That(openResponse.StatusCode).IsEqualTo(HttpStatusCode.OK);

        await app.StopAsync();
    }

    private sealed class TestHostEnvironment(string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "SharedFoundation.ContractGate.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
