namespace Shared.Foundation.Common.Configuration;

/// <summary>
/// CORS configuration settings model.
/// Binds to "Cors" section in appsettings.json.
/// </summary>
public class CorsSettings
{
    /// <summary>
    /// List of allowed origins for CORS.
    /// Use "*" for development to allow all origins.
    /// In production, specify exact origins (e.g., https://app.yourdomain.com)
    /// </summary>
    public string[] AllowedOrigins { get; set; } = new[] { "*" };
    
    /// <summary>
    /// Allowed HTTP methods (default: all methods)
    /// </summary>
    public string[]? AllowedMethods { get; set; }
    
    /// <summary>
    /// Allowed headers (default: all headers)
    /// </summary>
    public string[]? AllowedHeaders { get; set; }
    
    /// <summary>
    /// Whether to allow credentials (required for SignalR with authentication)
    /// </summary>
    public bool AllowCredentials { get; set; } = true;
    
    /// <summary>
    /// Exposed headers
    /// </summary>
    public string[]? ExposedHeaders { get; set; }
    
    /// <summary>
    /// Preflight cache duration in seconds
    /// </summary>
    public int? PreflightMaxAgeSeconds { get; set; }
}
