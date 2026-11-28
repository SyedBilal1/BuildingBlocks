namespace Shared.Foundation.Infrastructure.Persistence;

/// <summary>
/// No-operation implementation of IUnitOfWork for microservices that don't use a database.
/// Provides architectural consistency for CQRS, MediatR pipelines, and Clean Architecture
/// without requiring DbContext or database dependencies.
/// </summary>
/// <remarks>
/// Use cases:
/// - Azure Data Lake integrations
/// - Fabric Pipeline APIs
/// - External API aggregations
/// - Message-only microservices
/// - File processing services
/// - Any non-database microservice requiring IUnitOfWork for architectural alignment
/// </remarks>
public class NoOpUnitOfWork : IUnitOfWork
{
    private bool _disposed;
    private readonly Lazy<IRawSqlExecutor> _rawSqlExecutor;
    private readonly Lazy<IBulkInsertService> _bulkInsertService;

    /// <summary>
    /// Initializes a new instance of NoOpUnitOfWork.
    /// </summary>
    public NoOpUnitOfWork()
    {
        // Initialize no-op raw SQL executor
        _rawSqlExecutor = new Lazy<IRawSqlExecutor>(() => new NoOpRawSqlExecutor());
        _bulkInsertService = new Lazy<IBulkInsertService>(() => new NoOpBulkInsertService());
    }

    /// <summary>
    /// Returns a no-op raw SQL executor that always returns zero rows affected.
    /// This allows code using raw SQL to remain consistent across database and non-database services.
    /// </summary>
    public IRawSqlExecutor RawSql => _rawSqlExecutor.Value;

    /// <summary>
    /// Returns a no-op bulk insert service.
    /// </summary>
    public IBulkInsertService BulkInsert => _bulkInsertService.Value;

    /// <summary>
    /// Returns a no-op repository. Throws InvalidOperationException if used.
    /// </summary>
    /// <typeparam name="T">Entity type</typeparam>
    /// <returns>No-op repository instance</returns>
    /// <exception cref="InvalidOperationException">Always thrown when repository is accessed</exception>
    public IGenericRepository<T> Repository<T>() where T : class
    {
        throw new InvalidOperationException(
            "NoOpUnitOfWork does not support repository operations. " +
            "This is a no-database implementation for architectural consistency only. " +
            "If you need database access, use AddPersistence<TContext>() instead.");
    }

    /// <summary>
    /// No-op save operation. Always returns 0 (no changes).
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Always returns 0</returns>
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // No database, no changes to save
        return Task.FromResult(0);
    }

    /// <summary>
    /// No-op transaction begin. Returns a no-op transaction.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>No-op transaction that auto-commits without side effects</returns>
    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        // Return a no-op transaction
        IDbContextTransaction transaction = new NoOpTransaction();
        return Task.FromResult(transaction);
    }

    /// <summary>
    /// Executes an operation in the no-op transaction boundary.
    /// </summary>
    public async Task<TResponse> ExecuteInTransactionAsync<TResponse>(
        Func<CancellationToken, Task<TResponse>> operation,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);
        return await operation(cancellationToken);
    }

    /// <summary>
    /// No-op transaction begin with adapter. Returns a no-op transaction adapter.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>No-op transaction adapter that auto-commits without side effects</returns>
    public Task<IUnitOfWorkTransaction> BeginTransactionWithAdapterAsync(CancellationToken cancellationToken = default)
    {
        // Return a no-op transaction adapter
        IUnitOfWorkTransaction adapter = new NoOpUnitOfWorkTransactionAdapter();
        return Task.FromResult(adapter);
    }

    /// <summary>
    /// No-op commit. Always succeeds without side effects.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    public Task CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        // No transaction to commit
        return Task.CompletedTask;
    }

    /// <summary>
    /// No-op rollback. Always succeeds without side effects.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    public Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
    {
        // No transaction to rollback
        return Task.CompletedTask;
    }

    /// <summary>
    /// Disposes resources. No-op since there's no database connection.
    /// </summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Protected dispose pattern implementation.
    /// </summary>
    /// <param name="disposing">True if disposing managed resources</param>
    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            if (disposing)
            {
                // No managed resources to dispose
            }

            _disposed = true;
        }
    }

    /// <summary>
    /// No-op transaction implementation for BeginTransactionAsync.
    /// </summary>
    private class NoOpTransaction : IDbContextTransaction
    {
        public Guid TransactionId { get; } = Guid.NewGuid();

        public void Commit()
        {
            // No-op
        }

        public Task CommitAsync(CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public void Rollback()
        {
            // No-op
        }

        public Task RollbackAsync(CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public void Dispose()
        {
            // No-op
        }

        public ValueTask DisposeAsync()
        {
            return ValueTask.CompletedTask;
        }
    }

    /// <summary>
    /// No-op transaction adapter implementation for BeginTransactionWithAdapterAsync.
    /// </summary>
    private class NoOpUnitOfWorkTransactionAdapter : IUnitOfWorkTransaction
    {
        public bool IsCommitted => true;
        public bool IsRolledBack => false;
        public bool IsActive => false;

        public Task CommitAsync(CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task RollbackAsync(CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public void Dispose()
        {
            // No-op
        }

        public ValueTask DisposeAsync()
        {
            return ValueTask.CompletedTask;
        }
    }
}
