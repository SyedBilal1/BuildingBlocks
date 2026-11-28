namespace Shared.Foundation.Extensions;

/// <summary>
/// Extension methods for configuring Okta JWT authentication
/// </summary>
public static class OktaAuthenticationServiceExtensions
{
    /// <summary>
    /// Configures Okta JWT Bearer authentication.
    /// Validates tokens issued by Okta authorization server.
    /// </summary>
    /// <param name="services">Service collection</param>
    /// <param name="configuration">Application configuration</param>
    /// <returns>Service collection for chaining</returns>
    public static IServiceCollection AddOktaAuthentication(
        this IServiceCollection services, 
        IConfiguration configuration)
    {
        // Bind Okta configuration
        var oktaOptions = configuration.GetSection("Okta").Get<OktaOptions>();
        
        if (oktaOptions == null)
        {
            throw new InvalidOperationException(
                "Okta configuration is missing. Please configure 'Okta' section in appsettings.json");
        }
        
        // Validate configuration
        if (string.IsNullOrWhiteSpace(oktaOptions.Issuer))
        {
            throw new InvalidOperationException(
                "Okta issuer is not configured. Please set 'Okta:Issuer' in appsettings.json");
        }
        
        if (string.IsNullOrWhiteSpace(oktaOptions.Audience))
        {
            throw new InvalidOperationException(
                "Okta audience is not configured. Please set 'Okta:Audience' in appsettings.json");
        }

        // Register options
        services.Configure<OktaOptions>(configuration.GetSection("Okta"));

        services.AddAuthentication(options =>
        {
            // Set JWT Bearer as the default authentication scheme
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            // Okta authorization server configuration
            options.Authority = oktaOptions.Issuer;
            options.Audience = oktaOptions.Audience;
            
            // Token validation parameters
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = oktaOptions.Issuer,
                
                ValidateAudience = true,
                ValidAudience = oktaOptions.Audience,
                
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromMinutes(oktaOptions.ClockSkewMinutes),
                
                ValidateIssuerSigningKey = true,
                
                // Claim mappings
                NameClaimType = oktaOptions.ClaimTypes.Name,
                RoleClaimType = oktaOptions.ClaimTypes.Role
            };
            
            // HTTPS metadata requirement
            options.RequireHttpsMetadata = oktaOptions.RequireHttpsMetadata;
            
            // Save token for later use (e.g., in SignalR)
            options.SaveToken = true;
            
            // Configure events for logging and debugging
            options.Events = new JwtBearerEvents
            {
                OnAuthenticationFailed = context =>
                {
                    var logger = context.HttpContext.RequestServices
                        .GetRequiredService<ILogger<OktaOptions>>();
                    
                    logger.LogError(
                        context.Exception, 
                        "Authentication failed: {Message}", 
                        context.Exception.Message);
                    
                    return Task.CompletedTask;
                },
                
                OnTokenValidated = context =>
                {
                    var logger = context.HttpContext.RequestServices
                        .GetRequiredService<ILogger<OktaOptions>>();
                    
                    var userId = context.Principal?.FindFirst("sub")?.Value 
                              ?? context.Principal?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                    
                    logger.LogInformation(
                        "Token validated successfully for user: {UserId}", 
                        userId);
                    
                    return Task.CompletedTask;
                },
                
                OnChallenge = context =>
                {
                    var logger = context.HttpContext.RequestServices
                        .GetRequiredService<ILogger<OktaOptions>>();
                    
                    logger.LogWarning(
                        "Authentication challenge triggered. Error: {Error}, Description: {Description}", 
                        context.Error, 
                        context.ErrorDescription);
                    
                    return Task.CompletedTask;
                },
                
                // SignalR-specific: Extract token from query string
                OnMessageReceived = context =>
                {
                    var accessToken = context.Request.Query["access_token"];
                    var path = context.HttpContext.Request.Path;
                    
                    // If the request is for SignalR hub and has a token in query string
                    if (!string.IsNullOrEmpty(accessToken) && 
                        path.StartsWithSegments("/hubs"))
                    {
                        context.Token = accessToken;
                    }
                    
                    return Task.CompletedTask;
                }
            };
        });

        return services;
    }
}
