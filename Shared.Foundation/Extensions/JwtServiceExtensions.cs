namespace Shared.Foundation.Extensions;

/// <summary>
/// Extension methods for registering JWT authentication services.
/// </summary>
public static class JwtServiceExtensions
{
    /// <summary>
    /// Registers JWT authentication with the specified configuration section.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The configuration section containing JWT options.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Bind JWT options
        services.Configure<JwtOptions>(configuration);

        var jwtOptions = configuration.Get<JwtOptions>();
        if (jwtOptions == null)
            throw new InvalidOperationException("JWT options are not configured.");

        // Register JWT Token Service
        services.AddScoped<IJwtTokenService, JwtTokenService>();

        // Configure Authentication
        var key = Encoding.UTF8.GetBytes(jwtOptions.SecretKey);

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.SaveToken = true;
            options.RequireHttpsMetadata = false; // Set to true in production
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = jwtOptions.ValidateIssuer,
                ValidateAudience = jwtOptions.ValidateAudience,
                ValidateLifetime = jwtOptions.ValidateLifetime,
                ValidateIssuerSigningKey = jwtOptions.ValidateIssuerSigningKey,
                ValidIssuer = jwtOptions.Issuer,
                ValidAudience = jwtOptions.Audience,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ClockSkew = TimeSpan.Zero
            };
        });

        return services;
    }

    /// <summary>
    /// Registers only the JWT token service without authentication middleware.
    /// Use this if you only need token generation/validation without full authentication.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The configuration section containing JWT options.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddJwtTokenService(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Bind JWT options
        services.Configure<JwtOptions>(configuration);

        // Register JWT Token Service
        services.AddScoped<IJwtTokenService, JwtTokenService>();

        return services;
    }
}
