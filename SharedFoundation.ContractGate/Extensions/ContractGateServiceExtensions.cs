using Shared.Foundation.Extensions;
using SharedFoundation.ContractGate.Configuration;

namespace SharedFoundation.ContractGate.Extensions;

/// <summary>
/// Dependency injection and pipeline registration extensions for <c>SharedFoundation.ContractGate</c>
/// with fail-closed <c>Development</c> / <c>dev</c> environment isolation.
/// </summary>
public static class ContractGateServiceExtensions
{
    /// <summary>
    /// Registers <c>SharedFoundation.ContractGate</c> options and OpenAPI Okta security conventions
    /// strictly for <c>Development</c> / <c>dev</c> environments.
    /// Throws <see cref="InvalidOperationException"/> if invoked in <c>QA</c>, <c>UAT</c>, <c>Staging</c>, <c>Production</c>, or any unknown environment.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <param name="environment">The current host environment.</param>
    /// <param name="configure">Optional callback to customize <see cref="ContractGateOptions"/>.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddSharedFoundationContractGate(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment,
        Action<ContractGateOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(environment);

        ContractGateEnvironmentGuard.EnsureDevelopmentEnvironment(
            environment.EnvironmentName,
            configuration,
            nameof(AddSharedFoundationContractGate));

        var options = ContractGateOptions.Bind(configuration);
        options.EnforceEnvironmentGuard = true;
        configure?.Invoke(options);

        services.Configure<ContractGateOptions>(configuration.GetSection(ContractGateOptions.SectionName));
        services.PostConfigure<ContractGateOptions>(configured =>
        {
            configured.EnforceEnvironmentGuard = true;
            configure?.Invoke(configured);
        });

        if (options.EnableOktaOpenApiSecurity)
        {
            services.Configure<SwaggerGenOptions>(swaggerOptions => swaggerOptions.AddSharedFoundationOktaSecurity());
        }

        return services;
    }

    /// <summary>
    /// Registers the development-only trace context middleware in the request pipeline strictly when running in
    /// <c>Development</c> or <c>dev</c>. Throws <see cref="InvalidOperationException"/> in higher environments.
    /// </summary>
    /// <param name="app">The application builder.</param>
    /// <param name="environment">The current host environment.</param>
    /// <returns>The application builder for chaining.</returns>
    public static IApplicationBuilder UseSharedFoundationContractGate(
        this IApplicationBuilder app,
        IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentNullException.ThrowIfNull(environment);

        return app.UseSharedFoundationTraceContext(environment);
    }
}
