namespace Shared.Foundation.Infrastructure.Persistence;

/// <summary>
/// Adapter that wraps IDbContextTransaction to provide a simplified transaction interface.
/// Disposal of the underlying relational transaction rolls back uncommitted changes.
/// </summary>
public class UnitOfWorkTransactionAdapter : Application.Interfaces.UnitOfWork.IUnitOfWorkTransaction
{
    private readonly IDbContextTransaction _transaction;
    private bool _disposed;
    private bool _isCommitted;
    private bool _isRolledBack;

    /// <summary>
    /// Initializes a new instance of the <see cref="UnitOfWorkTransactionAdapter"/> class.
    /// </summary>
    /// <param name="transaction">The underlying database transaction.</param>
    public UnitOfWorkTransactionAdapter(IDbContextTransaction transaction)
    {
        _transaction = transaction ?? throw new ArgumentNullException(nameof(transaction));
    }

    /// <inheritdoc/>
    public bool IsCommitted => _isCommitted;

    /// <inheritdoc/>
    public bool IsRolledBack => _isRolledBack;

    /// <inheritdoc/>
    public bool IsActive => !_isCommitted && !_isRolledBack && !_disposed;

    /// <inheritdoc/>
    public async Task CommitAsync(CancellationToken cancellationToken = default)
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(UnitOfWorkTransactionAdapter));

        if (_isCommitted)
            throw new InvalidOperationException("Transaction has already been committed.");

        if (_isRolledBack)
            throw new InvalidOperationException("Transaction has already been rolled back.");

        await _transaction.CommitAsync(cancellationToken);
        _isCommitted = true;
    }

    /// <inheritdoc/>
    public async Task RollbackAsync(CancellationToken cancellationToken = default)
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(UnitOfWorkTransactionAdapter));

        if (_isCommitted)
            throw new InvalidOperationException("Cannot rollback a committed transaction.");

        if (_isRolledBack)
            return; // Already rolled back, nothing to do

        await _transaction.RollbackAsync(cancellationToken);
        _isRolledBack = true;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        await DisposeAsyncCore();
        Dispose(false);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (_disposed)
            return;

        if (disposing)
        {
            _transaction.Dispose();
            _isRolledBack = !_isCommitted;
        }

        _disposed = true;
    }

    protected virtual async ValueTask DisposeAsyncCore()
    {
        if (_disposed)
            return;

        await _transaction.DisposeAsync();
        _isRolledBack = !_isCommitted;
        _disposed = true;
    }
}
