namespace Shared.Foundation.Infrastructure.Persistence;

/// <summary>
/// Base DbContext with audit and soft delete support.
/// Consuming microservices should inherit from this class.
/// </summary>
public abstract class BaseDbContext : DbContext
{
    private readonly string? _currentUserId;

    protected BaseDbContext(DbContextOptions options) : base(options)
    {
    }

    protected BaseDbContext(DbContextOptions options, string? currentUserId) : base(options)
    {
        _currentUserId = currentUserId;
    }

    /// <summary>
    /// Override to apply audit fields and soft delete logic before saving.
    /// </summary>
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplyAuditInformation();
        ApplySoftDeleteFilter();
        return await base.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Override to apply audit fields and soft delete logic before saving.
    /// </summary>
    public override int SaveChanges()
    {
        ApplyAuditInformation();
        ApplySoftDeleteFilter();
        return base.SaveChanges();
    }

    /// <summary>
    /// Applies audit information to entities that implement IAuditableEntity.
    /// </summary>
    private void ApplyAuditInformation()
    {
        var entries = ChangeTracker.Entries<IAuditableEntity>();

        foreach (var entry in entries)
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedAt = DateTime.UtcNow;
                    entry.Entity.CreatedBy = _currentUserId;
                    break;

                case EntityState.Modified:
                    entry.Entity.ModifiedAt = DateTime.UtcNow;
                    entry.Entity.ModifiedBy = _currentUserId;
                    break;
            }
        }
    }

    /// <summary>
    /// Applies soft delete logic to entities that implement ISoftDeletable.
    /// </summary>
    private void ApplySoftDeleteFilter()
    {
        var entries = ChangeTracker.Entries<ISoftDeletable>()
            .Where(e => e.State == EntityState.Deleted);

        foreach (var entry in entries)
        {
            entry.State = EntityState.Modified;
            entry.Entity.IsDeleted = true;
            entry.Entity.DeletedAt = DateTime.UtcNow;
            entry.Entity.DeletedBy = _currentUserId;
        }
    }

    /// <summary>
    /// Configure global query filters for soft delete.
    /// </summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply global query filter for soft delete
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(ISoftDeletable).IsAssignableFrom(entityType.ClrType))
            {
                var parameter = Expression.Parameter(entityType.ClrType, "e");
                var property = Expression.Property(parameter, nameof(ISoftDeletable.IsDeleted));
                var filter = Expression.Lambda(Expression.Equal(property, Expression.Constant(false)), parameter);

                modelBuilder.Entity(entityType.ClrType).HasQueryFilter(filter);
            }
        }
    }
}
