namespace Shared.Foundation.Extensions;

/// <summary>
/// Extension methods for configuring Okta scope-based authorization
/// </summary>
public static class OktaAuthorizationServiceExtensions
{
    /// <summary>
    /// Configures authorization policies based on Okta scopes.
    /// Creates a policy for each configured scope in appsettings.json.
    /// </summary>
    /// <param name="services">Service collection</param>
    /// <param name="configuration">Application configuration</param>
    /// <returns>Service collection for chaining</returns>
    public static IServiceCollection AddOktaAuthorization(
        this IServiceCollection services, 
        IConfiguration configuration)
    {
        // Get Okta configuration
        var oktaOptions = configuration.GetSection("Okta").Get<OktaOptions>();
        
        if (oktaOptions == null || oktaOptions.Scopes == null || !oktaOptions.Scopes.Any())
        {
            throw new InvalidOperationException(
                "No Okta scopes configured. Please configure 'Okta:Scopes' in appsettings.json");
        }

        var scopeClaimType = oktaOptions.ClaimTypes.Scope;

        services.AddAuthorization(options =>
        {
            // Create a policy for each configured scope
            foreach (var scope in oktaOptions.Scopes)
            {
                var policyName = scope.Key;      // e.g., "email", "openid", "profile"
                var scopeValue = scope.Value;    // e.g., "email", "openid", "profile"
                
                if (string.IsNullOrWhiteSpace(policyName) || string.IsNullOrWhiteSpace(scopeValue))
                {
                    continue; // Skip invalid configurations
                }
                
                options.AddPolicy(policyName, policy =>
                {
                    policy.RequireAssertion(context =>
                    {
                        // Extract scope claims from the token
                        // Okta may send scopes as space-separated string or individual claims
                        var scopeClaims = context.User.Claims
                            .Where(c => c.Type == scopeClaimType)
                            .SelectMany(c => c.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                            .Select(s => s.Trim())
                            .ToHashSet(StringComparer.OrdinalIgnoreCase);
                        
                        // Check if the required scope is present
                        var hasRequiredScope = scopeClaims.Contains(scopeValue);
                        
                        if (!hasRequiredScope)
                        {
                            var logger = context.Resource as ILogger;
                            logger?.LogWarning(
                                "User does not have required scope '{Scope}'. Available scopes: {Scopes}",
                                scopeValue,
                                string.Join(", ", scopeClaims));
                        }
                        
                        return hasRequiredScope;
                    });
                });
            }
        });

        return services;
    }

    /// <summary>
    /// Adds both Okta authentication and authorization in a single call.
    /// </summary>
    /// <param name="services">Service collection</param>
    /// <param name="configuration">Application configuration</param>
    /// <returns>Service collection for chaining</returns>
    public static IServiceCollection AddOktaAuthenticationAndAuthorization(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOktaAuthentication(configuration);
        services.AddOktaAuthorization(configuration);
        return services;
    }
}
