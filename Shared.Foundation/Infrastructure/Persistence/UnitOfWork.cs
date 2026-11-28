using Shared.Foundation.Extensions;

namespace Shared.Foundation.Infrastructure.Persistence;

/// <summary>
/// Unit of Work implementation for managing database transactions, repositories, and raw SQL execution.
/// </summary>
public class UnitOfWork : IUnitOfWork
{
    private readonly DbContext _context;
    private readonly Dictionary<Type, object> _repositories;
    private readonly Lazy<IRawSqlExecutor> _rawSqlExecutor;
    private readonly IBulkInsertService _bulkInsertService;
    private IDbContextTransaction? _transaction;
    private bool _disposed;

    public UnitOfWork(
        DbContext context,
        ILogger<RawSqlExecutor> logger,
        IBulkInsertService bulkInsertService,
        Application.Interfaces.RawSql.IQueryProvider? queryProvider = null)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _bulkInsertService = bulkInsertService ?? throw new ArgumentNullException(nameof(bulkInsertService));
        _repositories = new Dictionary<Type, object>();
        
        // Initialize RawSqlExecutor lazily
        _rawSqlExecutor = new Lazy<IRawSqlExecutor>(() => 
            new Infrastructure.RawSql.RawSqlExecutor(_context, logger, queryProvider));
    }

    /// <summary>
    /// Gets the raw SQL executor for executing parameterized SQL queries and commands.
    /// </summary>
    public IRawSqlExecutor RawSql => _rawSqlExecutor.Value;

    /// <summary>
    /// Gets the bulk insert service for high-volume writes.
    /// </summary>
    public IBulkInsertService BulkInsert => _bulkInsertService;

    /// <summary>
    /// Gets a repository for the specified entity type.
    /// Creates a new repository instance if it doesn't exist.
    /// </summary>
    public IGenericRepository<T> Repository<T>() where T : class
    {
        var type = typeof(T);

        if (!_repositories.ContainsKey(type))
        {
            var repositoryInstance = new GenericRepository<T>(_context);
            _repositories.Add(type, repositoryInstance);
        }

        return (IGenericRepository<T>)_repositories[type];
    }

    /// <summary>
    /// Saves all changes made in this unit of work to the database.
    /// </summary>
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Begins a new database transaction.
    /// </summary>
    public async Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        _transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        return _transaction;
    }

    /// <summary>
    /// Executes an operation inside a database transaction using the provider execution strategy.
    /// </summary>
    public async Task<TResponse> ExecuteInTransactionAsync<TResponse>(
        Func<CancellationToken, Task<TResponse>> operation,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);

        return await _context.ExecuteInRetryableTransactionAsync(async (transaction, operationCancellationToken) =>
        {
            _transaction = transaction;

            try
            {
                return await operation(operationCancellationToken);
            }
            finally
            {
                _transaction = null;
            }
        }, cancellationToken);
    }

    /// <summary>
    /// Begins a new database transaction and returns a transaction adapter.
    /// The adapter automatically rolls back the transaction on disposal if not explicitly committed.
    /// The returned adapter exclusively owns transaction completion and disposal.
    /// </summary>
    public async Task<Application.Interfaces.UnitOfWork.IUnitOfWorkTransaction> BeginTransactionWithAdapterAsync(CancellationToken cancellationToken = default)
    {
        var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        return new UnitOfWorkTransactionAdapter(transaction);
    }

    /// <summary>
    /// Commits the current transaction.
    /// </summary>
    public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction != null)
        {
            var transaction = _transaction;
            _transaction = null;
            Exception? operationException = null;
            try
            {
                await transaction.CommitAsync(cancellationToken);
            }
            catch (Exception exception)
            {
                operationException = exception;
                throw;
            }
            finally
            {
                await SqlServerPersistenceExtensions.DisposeTransactionAsync(transaction, operationException);
            }
        }
    }

    /// <summary>
    /// Rolls back the current transaction.
    /// </summary>
    public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction != null)
        {
            var transaction = _transaction;
            _transaction = null;
            Exception? operationException = null;
            try
            {
                await transaction.RollbackAsync(cancellationToken);
            }
            catch (Exception exception)
            {
                operationException = exception;
                throw;
            }
            finally
            {
                await SqlServerPersistenceExtensions.DisposeTransactionAsync(transaction, operationException);
            }
        }
    }

    /// <summary>
    /// Disposes the unit of work and its resources.
    /// </summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            if (disposing)
            {
                Exception? transactionException = null;
                try
                {
                    _transaction?.Dispose();
                }
                catch (Exception exception)
                {
                    transactionException = exception;
                    throw;
                }
                finally
                {
                    _transaction = null;
                    _disposed = true;
                    try
                    {
                        _context.Dispose();
                    }
                    catch (Exception contextException) when (transactionException != null)
                    {
                        transactionException.Data["Shared.Foundation.ContextDisposalFailure"] = contextException;
                    }
                }
            }

            _disposed = true;
        }
    }
}
