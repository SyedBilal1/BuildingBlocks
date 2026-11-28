namespace Shared.Foundation.Infrastructure.Security.Options;

/// <summary>
/// Okta configuration settings model.
/// Binds to "Okta" section in appsettings.json.
/// </summary>
public class OktaOptions
{
    /// <summary>
    /// Okta authorization server URL (e.g., https://your-domain.okta.com/oauth2/default)
    /// </summary>
    public string Issuer { get; set; } = string.Empty;
    
    /// <summary>
    /// API audience identifier (e.g., api://default)
    /// </summary>
    public string Audience { get; set; } = string.Empty;
    
    /// <summary>
    /// Claim type mappings
    /// </summary>
    public ClaimTypesSettings ClaimTypes { get; set; } = new();
    
    /// <summary>
    /// Configured scopes for authorization policies
    /// </summary>
    public Dictionary<string, string> Scopes { get; set; } = new();
    
    /// <summary>
    /// Whether to require HTTPS for metadata endpoint (set to false for local development)
    /// </summary>
    public bool RequireHttpsMetadata { get; set; } = true;
    
    /// <summary>
    /// Clock skew for token validation (default: 5 minutes)
    /// </summary>
    public int ClockSkewMinutes { get; set; } = 5;
}

/// <summary>
/// Claim type settings for mapping Okta claims to application claims
/// </summary>
public class ClaimTypesSettings
{
    /// <summary>
    /// Claim type for scope (default: http://schemas.microsoft.com/identity/claims/scope)
    /// </summary>
    public string Scope { get; set; } = "http://schemas.microsoft.com/identity/claims/scope";
    
    /// <summary>
    /// Claim type for name
    /// </summary>
    public string Name { get; set; } = "name";
    
    /// <summary>
    /// Claim type for roles/groups
    /// </summary>
    public string Role { get; set; } = "groups";
}
