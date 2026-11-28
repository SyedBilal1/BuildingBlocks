namespace Shared.Foundation.Application.Interfaces.UnitOfWork;

/// <summary>
/// Unit of Work interface for managing database transactions, repositories, and raw SQL execution.
/// </summary>
/// <remarks>
/// <para>The Unit of Work pattern provides a transactional boundary for database operations,
/// ensuring atomicity and consistency across multiple repository operations and raw SQL executions.</para>
/// 
/// <para><strong>Design Principles:</strong></para>
/// <list type="bullet">
///   <item>All database operations should go through Unit of Work (repository or raw SQL)</item>
///   <item>Raw SQL participates in the same transaction as repository operations</item>
///   <item>DbContext is never exposed directly to consuming code</item>
///   <item>Transactions are explicit and controlled by business logic</item>
/// </list>
/// </remarks>
public interface IUnitOfWork : IDisposable
{
    /// <summary>
    /// Gets a repository for the specified entity type.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    IGenericRepository<T> Repository<T>() where T : class;

    /// <summary>
    /// Gets the raw SQL executor for executing parameterized SQL queries and commands.
    /// Raw SQL execution participates in the current Unit of Work transaction.
    /// </summary>
    /// <remarks>
    /// <para><strong>When to Use:</strong></para>
    /// <list type="bullet">
    ///   <item>Bulk operations (INSERT/UPDATE/DELETE with complex criteria)</item>
    ///   <item>Complex multi-table joins with dynamic filtering</item>
    ///   <item>Database-specific features (CTEs, window functions, etc.)</item>
    ///   <item>Performance-critical operations requiring server-side execution</item>
    /// </list>
    /// 
    /// <para><strong>When NOT to Use:</strong></para>
    /// <list type="bullet">
    ///   <item>Simple CRUD operations (use Repository instead)</item>
    ///   <item>Operations requiring change tracking</item>
    ///   <item>Cross-database portable queries</item>
    /// </list>
    /// </remarks>
    IRawSqlExecutor RawSql { get; }

    /// <summary>
    /// Gets the bulk insert service for high-volume, provider-optimized inserts that still honor Unit of Work boundaries.
    /// </summary>
    IBulkInsertService BulkInsert { get; }

    /// <summary>
    /// Saves all changes made in this unit of work to the database.
    /// </summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Begins a new database transaction.
    /// </summary>
    Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes an operation inside a database transaction using the provider execution strategy.
    /// </summary>
    Task<TResponse> ExecuteInTransactionAsync<TResponse>(
        Func<CancellationToken, Task<TResponse>> operation,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Begins a new database transaction and returns a transaction adapter.
    /// The adapter automatically rolls back the transaction on disposal if not explicitly committed.
    /// Commit, rollback, and disposal belong to the returned adapter, not the Unit of Work.
    /// </summary>
    Task<IUnitOfWorkTransaction> BeginTransactionWithAdapterAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Commits the current transaction.
    /// </summary>
    Task CommitTransactionAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Rolls back the current transaction.
    /// </summary>
    Task RollbackTransactionAsync(CancellationToken cancellationToken = default);
}
