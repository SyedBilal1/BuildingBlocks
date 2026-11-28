using SharedFoundation.ContractGate.Configuration;

namespace Shared.Foundation.Extensions;

/// <summary>
/// Extension methods for wiring up the Shared Foundation trace context middleware.
/// </summary>
public static class TraceContextExtensions
{
    /// <summary>
    /// Adds <see cref="Common.Middleware.TraceContextMiddleware"/> to the ASP.NET Core pipeline. Call it first, before
    /// <see cref="ExceptionHandlingServiceExtensions.UseSharedFoundationExceptionHandling"/>, so the
    /// trace ID is set before the exception middleware writes it into an error response and the
    /// completion line logs the final status code.
    /// </summary>
    /// <remarks>
    /// When an <see cref="IHostEnvironment"/> is registered in <see cref="IApplicationBuilder.ApplicationServices"/>,
    /// this method enforces fail-closed environment isolation unless the host is running in <c>Development</c> or <c>dev</c>.
    /// </remarks>
    /// <param name="app">The application builder.</param>
    /// <returns>The application builder for chaining.</returns>
    public static IApplicationBuilder UseSharedFoundationTraceContext(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var configuration = app.ApplicationServices.GetService<IConfiguration>();
        var options = app.ApplicationServices.GetService<IOptions<ContractGateOptions>>()?.Value
            ?? ContractGateOptions.Bind(configuration);

        if (options.EnforceEnvironmentGuard)
        {
            var hostEnvironment = app.ApplicationServices.GetService<IHostEnvironment>();
            if (hostEnvironment is not null)
            {
                ContractGateEnvironmentGuard.EnsureDevelopmentEnvironment(
                    hostEnvironment.EnvironmentName,
                    configuration,
                    nameof(UseSharedFoundationTraceContext));
            }
        }

        if (!options.EnableTraceContext)
        {
            return app;
        }

        app.UseMiddleware<Common.Middleware.TraceContextMiddleware>();
        return app;
    }

    /// <summary>
    /// Adds <see cref="Common.Middleware.TraceContextMiddleware"/> to the ASP.NET Core pipeline after explicitly verifying
    /// the supplied <paramref name="environment"/> is <c>Development</c> or <c>dev</c>.
    /// </summary>
    /// <param name="app">The application builder.</param>
    /// <param name="environment">The current host environment.</param>
    /// <returns>The application builder for chaining.</returns>
    public static IApplicationBuilder UseSharedFoundationTraceContext(
        this IApplicationBuilder app,
        IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentNullException.ThrowIfNull(environment);

        var configuration = app.ApplicationServices.GetService<IConfiguration>();
        ContractGateEnvironmentGuard.EnsureDevelopmentEnvironment(
            environment.EnvironmentName,
            configuration,
            nameof(UseSharedFoundationTraceContext));

        var options = app.ApplicationServices.GetService<IOptions<ContractGateOptions>>()?.Value
            ?? ContractGateOptions.Bind(configuration);

        if (!options.EnableTraceContext)
        {
            return app;
        }

        app.UseMiddleware<Common.Middleware.TraceContextMiddleware>();
        return app;
    }
}
