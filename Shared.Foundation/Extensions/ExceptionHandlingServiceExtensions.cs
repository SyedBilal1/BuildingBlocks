namespace Shared.Foundation.Extensions;

/// <summary>
/// Extension methods for wiring up Shared Foundation global exception handling.
/// </summary>
public static class ExceptionHandlingServiceExtensions
{
    /// <summary>
    /// Registers dependencies required for the global exception middleware.
    /// Detailed error exposure defaults to the safe production behavior (generic messages for
    /// unexpected exceptions); use an overload accepting configuration or an options delegate to enable it.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddSharedFoundationExceptionHandling(this IServiceCollection services)
    {
        services.AddSharedFoundationLogging();
        services.AddOptions<GlobalExceptionHandlingOptions>();
        return services;
    }

    /// <summary>
    /// Registers dependencies required for the global exception middleware and binds
    /// <see cref="GlobalExceptionHandlingOptions"/> from configuration.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <param name="sectionName">
    /// The configuration section containing the exception handling options
    /// (defaults to <see cref="GlobalExceptionHandlingOptions.DefaultSectionName"/>, i.e. "ApiSettings").
    /// </param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddSharedFoundationExceptionHandling(
        this IServiceCollection services,
        IConfiguration configuration,
        string sectionName = GlobalExceptionHandlingOptions.DefaultSectionName)
    {
        services.AddSharedFoundationLogging();
        services.AddOptions<GlobalExceptionHandlingOptions>()
            .Bind(configuration.GetSection(sectionName));
        return services;
    }

    /// <summary>
    /// Registers dependencies required for the global exception middleware and configures
    /// <see cref="GlobalExceptionHandlingOptions"/> via a delegate.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Delegate to configure the exception handling options.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddSharedFoundationExceptionHandling(
        this IServiceCollection services,
        Action<GlobalExceptionHandlingOptions> configure)
    {
        services.AddSharedFoundationLogging();
        services.AddOptions<GlobalExceptionHandlingOptions>()
            .Configure(configure);
        return services;
    }

    /// <summary>
    /// Adds the Shared Foundation global exception middleware to the ASP.NET Core pipeline.
    /// </summary>
    /// <param name="app">The application builder.</param>
    /// <returns>The application builder for chaining.</returns>
    public static IApplicationBuilder UseSharedFoundationExceptionHandling(this IApplicationBuilder app)
    {
        app.UseMiddleware<GlobalExceptionMiddleware>();
        return app;
    }
}
