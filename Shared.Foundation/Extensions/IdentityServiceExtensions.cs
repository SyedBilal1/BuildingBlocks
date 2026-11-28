namespace Shared.Foundation.Extensions;

/// <summary>
/// Extension methods for registering Identity services.
/// Optional and pluggable - only use if Identity is needed.
/// </summary>
public static class IdentityServiceExtensions
{
    /// <summary>
    /// Registers ASP.NET Core Identity with the specified user and role types.
    /// </summary>
    /// <typeparam name="TUser">The user entity type.</typeparam>
    /// <typeparam name="TRole">The role entity type.</typeparam>
    /// <typeparam name="TContext">The Identity DbContext type.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The configuration (optional).</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddIdentitySupport<TUser, TRole, TContext>(
        this IServiceCollection services,
        IConfiguration? configuration = null)
        where TUser : IdentityUser
        where TRole : IdentityRole
        where TContext : DbContext
    {
        // Register Identity
        services.AddIdentity<TUser, TRole>(options =>
        {
            // Password settings (can be customized via configuration)
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = true;
            options.Password.RequiredLength = 8;

            // Lockout settings
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.AllowedForNewUsers = true;

            // User settings
            options.User.RequireUniqueEmail = true;
        })
        .AddEntityFrameworkStores<TContext>()
        .AddDefaultTokenProviders();

        // Register Identity Service
        services.AddScoped<IIdentityService<TUser>, IdentityService<TUser>>();

        return services;
    }

    /// <summary>
    /// Registers ASP.NET Core Identity with the specified user type and default role.
    /// </summary>
    /// <typeparam name="TUser">The user entity type.</typeparam>
    /// <typeparam name="TContext">The Identity DbContext type.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The configuration (optional).</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddIdentitySupport<TUser, TContext>(
        this IServiceCollection services,
        IConfiguration? configuration = null)
        where TUser : IdentityUser
        where TContext : DbContext
    {
        return services.AddIdentitySupport<TUser, IdentityRole, TContext>(configuration);
    }
}
