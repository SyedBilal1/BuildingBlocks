namespace Shared.Foundation.Infrastructure.Identity;

/// <summary>
/// Base Identity DbContext for consuming microservices.
/// Optional and pluggable - only use if Identity is needed.
/// </summary>
/// <typeparam name="TUser">The user entity type.</typeparam>
public abstract class IdentityDbContextBase<TUser> : IdentityDbContext<TUser>
    where TUser : IdentityUser
{
    protected IdentityDbContextBase(DbContextOptions options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Customize Identity schema if needed
        // Example: Change table names, add indexes, etc.
    }
}

/// <summary>
/// Base Identity DbContext with custom user and role types.
/// </summary>
/// <typeparam name="TUser">The user entity type.</typeparam>
/// <typeparam name="TRole">The role entity type.</typeparam>
public abstract class IdentityDbContextBase<TUser, TRole> : IdentityDbContext<TUser, TRole, string>
    where TUser : IdentityUser
    where TRole : IdentityRole
{
    protected IdentityDbContextBase(DbContextOptions options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Customize Identity schema if needed
    }
}
