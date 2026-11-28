namespace Shared.Foundation.Extensions;

/// <summary>
/// Extension methods for configuring CORS policies
/// </summary>
public static class CorsServiceExtensions
{
    /// <summary>
    /// Configures CORS policy based on environment-specific settings.
    /// Critical for SignalR to work with authentication.
    /// </summary>
    /// <param name="services">Service collection</param>
    /// <param name="configuration">Application configuration</param>
    /// <param name="policyName">Name of the CORS policy (default: "DynamicCorsPolicy")</param>
    /// <returns>Service collection for chaining</returns>
    public static IServiceCollection AddDynamicCors(
        this IServiceCollection services, 
        IConfiguration configuration,
        string policyName = "DynamicCorsPolicy")
    {
        var corsSettings = configuration.GetSection("Cors").Get<CorsSettings>() ?? new CorsSettings();
        
        // Register settings for DI
        services.Configure<CorsSettings>(configuration.GetSection("Cors"));
        
        var allowedOrigins = corsSettings.AllowedOrigins ?? Array.Empty<string>();
        
        services.AddCors(options =>
        {
            options.AddPolicy(policyName, policy =>
            {
                if (allowedOrigins.Contains("*"))
                {
                    // Development: Allow all origins
                    policy.SetIsOriginAllowed(_ => true);
                }
                else
                {
                    // Production: Specific origins only
                    policy.WithOrigins(allowedOrigins);
                }

                // Configure headers
                if (corsSettings.AllowedHeaders != null && corsSettings.AllowedHeaders.Length > 0)
                {
                    policy.WithHeaders(corsSettings.AllowedHeaders);
                }
                else
                {
                    policy.AllowAnyHeader();
                }

                // Configure methods
                if (corsSettings.AllowedMethods != null && corsSettings.AllowedMethods.Length > 0)
                {
                    policy.WithMethods(corsSettings.AllowedMethods);
                }
                else
                {
                    policy.AllowAnyMethod();
                }

                // Configure credentials (REQUIRED for SignalR authentication)
                if (corsSettings.AllowCredentials)
                {
                    policy.AllowCredentials();
                }

                // Configure exposed headers
                if (corsSettings.ExposedHeaders != null && corsSettings.ExposedHeaders.Length > 0)
                {
                    policy.WithExposedHeaders(corsSettings.ExposedHeaders);
                }

                // Configure preflight cache
                if (corsSettings.PreflightMaxAgeSeconds.HasValue)
                {
                    policy.SetPreflightMaxAge(TimeSpan.FromSeconds(corsSettings.PreflightMaxAgeSeconds.Value));
                }
            });
        });

        return services;
    }

    /// <summary>
    /// Adds a simple CORS policy allowing all origins, headers, and methods with credentials.
    /// Use only for development/testing purposes.
    /// </summary>
    /// <param name="services">Service collection</param>
    /// <param name="policyName">Name of the CORS policy (default: "AllowAll")</param>
    /// <returns>Service collection for chaining</returns>
    public static IServiceCollection AddAllowAllCors(
        this IServiceCollection services,
        string policyName = "AllowAll")
    {
        services.AddCors(options =>
        {
            options.AddPolicy(policyName, policy =>
            {
                policy.SetIsOriginAllowed(_ => true)
                      .AllowAnyHeader()
                      .AllowAnyMethod()
                      .AllowCredentials();
            });
        });

        return services;
    }
}
