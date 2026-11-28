using SharedFoundation.ContractGate.Configuration;

namespace Shared.Foundation.Extensions;

/// <summary>
/// Declares the Okta Bearer authentication in a service's OpenAPI document. The document requires
/// the Bearer scheme at its root, and every operation that ASP.NET Core lets through without
/// authentication says so explicitly with an empty requirement (<c>security: [{}]</c>), so the
/// document states what the service actually enforces.
/// </summary>
public static class OktaBearerOpenApiExtensions
{
    /// <summary>The key under <c>components.securitySchemes</c> and in the root <c>security</c>.</summary>
    public const string SchemeName = "Bearer";

    /// <summary>Adds the Bearer scheme, the root requirement, and the anonymous-operation filter.</summary>
    /// <param name="options">The Swashbuckle generator options of the service.</param>
    /// <returns>The same options for chaining.</returns>
    public static SwaggerGenOptions AddSharedFoundationOktaSecurity(this SwaggerGenOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        options.AddSecurityDefinition(SchemeName, new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Okta access token.",
        });
        options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference(SchemeName, document)] = [],
        });
        options.OperationFilter<AnonymousOperationFilter>();
        return options;
    }

    /// <summary>
    /// Adds the Bearer scheme, the root requirement, and the anonymous-operation filter after verifying
    /// that the host environment is a Development environment (<c>Development</c> or <c>dev</c>).
    /// </summary>
    /// <param name="options">The Swashbuckle generator options of the service.</param>
    /// <param name="environment">The current host environment.</param>
    /// <param name="configuration">Optional configuration for <see cref="ContractGateOptions"/>.</param>
    /// <returns>The same options for chaining.</returns>
    public static SwaggerGenOptions AddSharedFoundationOktaSecurity(
        this SwaggerGenOptions options,
        IHostEnvironment environment,
        IConfiguration? configuration = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(environment);

        ContractGateEnvironmentGuard.EnsureDevelopmentEnvironment(
            environment.EnvironmentName,
            configuration,
            nameof(AddSharedFoundationOktaSecurity));

        var devOptions = ContractGateOptions.Bind(configuration);
        if (!devOptions.EnableOktaOpenApiSecurity)
        {
            return options;
        }

        return options.AddSharedFoundationOktaSecurity();
    }

    /// <summary>
    /// Marks an operation <c>security: [{}]</c> when its endpoint allows anonymous access:
    /// <see cref="IAllowAnonymous"/> is present, or nothing requires authorization. This holds for
    /// a service without a fallback authorization policy, which is what
    /// <see cref="OktaAuthorizationServiceExtensions.AddOktaAuthenticationAndAuthorization"/> sets up:
    /// these are exactly the endpoints the authorization middleware lets through unauthenticated.
    /// </summary>
    internal sealed class AnonymousOperationFilter : IOperationFilter
    {
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            var metadata = context.ApiDescription.ActionDescriptor.EndpointMetadata;
            if (metadata.OfType<IAllowAnonymous>().Any() || !metadata.OfType<IAuthorizeData>().Any())
            {
                operation.Security = [new OpenApiSecurityRequirement()];
            }
        }
    }
}
