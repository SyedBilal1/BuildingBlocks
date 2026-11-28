namespace Shared.Foundation.Extensions;

/// <summary>
/// Extension methods for configuring the Shared Foundation logging abstraction.
/// </summary>
public static class LoggingServiceExtensions
{
    /// <summary>
    /// Registers the application logger wrapper and supporting dependencies.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddSharedFoundationLogging(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.TryAddScoped(typeof(IApplicationLogger<>), typeof(ApplicationLogger<>));

        return services;
    }
}
