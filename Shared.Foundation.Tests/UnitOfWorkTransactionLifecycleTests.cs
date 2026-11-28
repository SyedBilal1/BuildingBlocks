using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using System.Data.Common;
using Microsoft.Extensions.Logging.Abstractions;
using Shared.Foundation.Application.Interfaces.Persistence;
using Shared.Foundation.Extensions;
using Shared.Foundation.Infrastructure.Persistence;
using Shared.Foundation.Infrastructure.RawSql;

namespace Shared.Foundation.Tests;

public sealed class UnitOfWorkTransactionLifecycleTests
{
    [Test]
    public async Task ExecuteInTransactionAsync_Commits_OnSuccessfulOperation()
    {
        await using var scope = await SqliteScope.CreateAsync();
        var unitOfWork = scope.CreateUnitOfWork();

        var result = await unitOfWork.ExecuteInTransactionAsync(async cancellationToken =>
        {
            await scope.Context.Rows.AddAsync(new TransactionProbeRow { Name = "ok" }, cancellationToken);
            await scope.Context.SaveChangesAsync(cancellationToken);
            return 1;
        });

        var count = await scope.Context.Rows.CountAsync();

        await Assert.That(result).IsEqualTo(1);
        await Assert.That(count).IsEqualTo(1);
    }

    [Test]
    public async Task ExecuteInTransactionAsync_PreservesOriginalException_WhenRollbackAlsoFails()
    {
        var interceptor = new TransactionFailureInterceptor
        {
            RollbackException = new InvalidOperationException("No transaction remains to roll back.")
        };
        await using var scope = await SqliteScope.CreateAsync(interceptor);
        var unitOfWork = scope.CreateUnitOfWork();

        InvalidOperationException? thrown = null;

        try
        {
            await unitOfWork.ExecuteInTransactionAsync<int>(async cancellationToken =>
            {
                await scope.Context.Database.ExecuteSqlRawAsync("ROLLBACK;", cancellationToken);
                throw new InvalidOperationException("primary failure");
            });
        }
        catch (InvalidOperationException ex)
        {
            thrown = ex;
        }

        await Assert.That(thrown).IsNotNull();
        await Assert.That(thrown!.Message).IsEqualTo("primary failure");
        await Assert.That(thrown.Message.Contains("no corresponding BEGIN TRANSACTION", StringComparison.OrdinalIgnoreCase)).IsFalse();
        await Assert.That(thrown.Data["Shared.Foundation.RollbackFailure"]).IsNotNull();
        await Assert.That(scope.Context.Database.CurrentTransaction).IsNull();
    }

    [Test]
    public async Task ExecuteInRetryableTransactionAsync_PreservesOriginalException_WhenRollbackAlsoFails()
    {
        var interceptor = new TransactionFailureInterceptor
        {
            RollbackException = new InvalidOperationException("No transaction remains to roll back.")
        };
        await using var scope = await SqliteScope.CreateAsync(interceptor);

        InvalidOperationException? thrown = null;

        try
        {
            await scope.Context.ExecuteInRetryableTransactionAsync<int>(async (_, cancellationToken) =>
            {
                await scope.Context.Database.ExecuteSqlRawAsync("ROLLBACK;", cancellationToken);
                throw new InvalidOperationException("retryable failure");
            });
        }
        catch (InvalidOperationException ex)
        {
            thrown = ex;
        }

        await Assert.That(thrown).IsNotNull();
        await Assert.That(thrown!.Message).IsEqualTo("retryable failure");
        await Assert.That(thrown.Message.Contains("no corresponding BEGIN TRANSACTION", StringComparison.OrdinalIgnoreCase)).IsFalse();
        await Assert.That(thrown.Data["Shared.Foundation.RollbackFailure"]).IsNotNull();
        await Assert.That(scope.Context.Database.CurrentTransaction).IsNull();
    }

    [Test]
    public async Task ExecuteInTransactionAsync_RollsBackWritesAndAllowsNextTransaction()
    {
        await using var scope = await SqliteScope.CreateAsync();
        var unitOfWork = scope.CreateUnitOfWork();
        var exception = new InvalidOperationException("operation failed");
        Exception? thrown = null;

        try
        {
            await unitOfWork.ExecuteInTransactionAsync<int>(async cancellationToken =>
            {
                await unitOfWork.Repository<TransactionProbeRow>().AddAsync(
                    new TransactionProbeRow { Name = "repository" }, cancellationToken);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                await unitOfWork.RawSql.ExecuteNonQueryAsync(
                    "INSERT INTO Rows (Name) VALUES ('uncommitted');", cancellationToken: cancellationToken);
                throw exception;
            });
        }
        catch (Exception caught)
        {
            thrown = caught;
        }

        await Assert.That(ReferenceEquals(thrown, exception)).IsTrue();
        await Assert.That(await scope.Context.Rows.CountAsync()).IsEqualTo(0);
        await Assert.That(scope.Context.Database.CurrentTransaction).IsNull();
        await Assert.That(await unitOfWork.ExecuteInTransactionAsync(_ => Task.FromResult(2))).IsEqualTo(2);
    }

    [Test]
    public async Task ExecuteInTransactionAsync_CancellationDoesNotCancelRollback()
    {
        var interceptor = new TransactionFailureInterceptor();
        await using var scope = await SqliteScope.CreateAsync(interceptor);
        var unitOfWork = scope.CreateUnitOfWork();
        using var cancellation = new CancellationTokenSource();
        OperationCanceledException? thrown = null;

        try
        {
            await unitOfWork.ExecuteInTransactionAsync<int>(async cancellationToken =>
            {
                await scope.Context.Database.ExecuteSqlRawAsync("INSERT INTO Rows (Name) VALUES ('cancelled');", cancellationToken);
                cancellation.Cancel();
                cancellationToken.ThrowIfCancellationRequested();
                return 1;
            }, cancellation.Token);
        }
        catch (OperationCanceledException exception)
        {
            thrown = exception;
        }

        await Assert.That(thrown).IsNotNull();
        await Assert.That(interceptor.RollbackCount).IsEqualTo(1);
        await Assert.That(interceptor.RollbackToken.IsCancellationRequested).IsFalse();
        await Assert.That(await scope.Context.Rows.CountAsync()).IsEqualTo(0);
        await Assert.That(scope.Context.Database.CurrentTransaction).IsNull();
    }

    [Test]
    public async Task ExecuteInTransactionAsync_PreservesCommitFailureWhenRollbackFails()
    {
        var commitException = new InvalidOperationException("commit failed");
        var rollbackException = new InvalidOperationException("rollback failed");
        var interceptor = new TransactionFailureInterceptor
        {
            CommitException = commitException,
            RollbackException = rollbackException
        };
        await using var scope = await SqliteScope.CreateAsync(interceptor);
        Exception? thrown = null;

        try
        {
            await scope.CreateUnitOfWork().ExecuteInTransactionAsync(_ => Task.FromResult(1));
        }
        catch (Exception exception)
        {
            thrown = exception;
        }

        await Assert.That(ReferenceEquals(thrown, commitException)).IsTrue();
        await Assert.That(ReferenceEquals(thrown!.Data["Shared.Foundation.RollbackFailure"], rollbackException)).IsTrue();
        await Assert.That(scope.Context.Database.CurrentTransaction).IsNull();
    }

    [Test]
    public async Task RollbackTransactionAsync_DoesNotSuppressCompletedTransactionErrorsAndDisposesTransaction()
    {
        var rollbackException = new InvalidOperationException("Transaction completed unexpectedly.");
        var interceptor = new TransactionFailureInterceptor { RollbackException = rollbackException };
        await using var scope = await SqliteScope.CreateAsync(interceptor);
        var unitOfWork = scope.CreateUnitOfWork();
        await unitOfWork.BeginTransactionAsync();
        Exception? thrown = null;

        try
        {
            await unitOfWork.RollbackTransactionAsync();
        }
        catch (Exception exception)
        {
            thrown = exception;
        }

        await Assert.That(ReferenceEquals(thrown, rollbackException)).IsTrue();
        await Assert.That(scope.Context.Database.CurrentTransaction).IsNull();
        await unitOfWork.RollbackTransactionAsync();
        await Assert.That(interceptor.RollbackCount).IsEqualTo(1);
    }

    [Test]
    public async Task CommitTransactionAsync_FailurePropagatesAndDisposesTransaction()
    {
        var exception = new InvalidOperationException("commit failed");
        var interceptor = new TransactionFailureInterceptor { CommitException = exception };
        await using var scope = await SqliteScope.CreateAsync(interceptor);
        var unitOfWork = scope.CreateUnitOfWork();
        await unitOfWork.BeginTransactionAsync();
        Exception? thrown = null;

        try
        {
            await unitOfWork.CommitTransactionAsync();
        }
        catch (Exception caught)
        {
            thrown = caught;
        }

        await Assert.That(ReferenceEquals(thrown, exception)).IsTrue();
        await Assert.That(scope.Context.Database.CurrentTransaction).IsNull();
        await unitOfWork.CommitTransactionAsync();
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AdapterDisposal_PreservesCommittedWritesAndRollsBackUncommittedWrites(bool commit)
    {
        await using var scope = await SqliteScope.CreateAsync();
        var adapter = await scope.CreateUnitOfWork().BeginTransactionWithAdapterAsync();
        await scope.Context.Database.ExecuteSqlRawAsync("INSERT INTO Rows (Name) VALUES ('adapter');");

        if (commit)
        {
            await adapter.CommitAsync();
        }
        adapter.Dispose();

        await Assert.That(adapter.IsCommitted).IsEqualTo(commit);
        await Assert.That(adapter.IsRolledBack).IsEqualTo(!commit);
        await Assert.That(scope.Context.Database.CurrentTransaction).IsNull();
        await Assert.That(await scope.Context.Rows.CountAsync()).IsEqualTo(commit ? 1 : 0);
    }

    [Test]
    public async Task AdapterDisposal_RollsBackUncommittedWritesAndOwnsTransaction()
    {
        await using var scope = await SqliteScope.CreateAsync();
        var unitOfWork = scope.CreateUnitOfWork();
        var adapter = await unitOfWork.BeginTransactionWithAdapterAsync();
        await unitOfWork.RawSql.ExecuteNonQueryAsync("INSERT INTO Rows (Name) VALUES ('adapter');");

        await unitOfWork.CommitTransactionAsync();
        await Assert.That(adapter.IsActive).IsTrue();
        await adapter.DisposeAsync();

        await Assert.That(adapter.IsRolledBack).IsTrue();
        await Assert.That(adapter.IsActive).IsFalse();
        await Assert.That(scope.Context.Database.CurrentTransaction).IsNull();
        await Assert.That(await scope.Context.Rows.CountAsync()).IsEqualTo(0);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TransactionDisposalFailure_PreservesOriginalOperationFailure(bool useUnitOfWork)
    {
        var operationException = new InvalidOperationException("operation failed");
        var disposalException = new InvalidOperationException("disposal failed");
        var interceptor = new TransactionFailureInterceptor { DisposalException = disposalException };
        await using var scope = await SqliteScope.CreateAsync(interceptor);
        Exception? thrown = null;

        try
        {
            if (useUnitOfWork)
            {
                await scope.CreateUnitOfWork().ExecuteInTransactionAsync(_ => Task.FromException<int>(operationException));
            }
            else
            {
                await scope.Context.ExecuteInRetryableTransactionAsync((_, _) => Task.FromException<int>(operationException));
            }
        }
        catch (Exception exception)
        {
            thrown = exception;
        }

        await Assert.That(ReferenceEquals(thrown, operationException)).IsTrue();
        await Assert.That(ReferenceEquals(thrown!.Data["Shared.Foundation.TransactionDisposalFailure"], disposalException)).IsTrue();
    }

    [Test]
    public async Task TransactionDisposalFailure_AfterSuccessPropagates()
    {
        var disposalException = new InvalidOperationException("disposal failed");
        var interceptor = new TransactionFailureInterceptor { DisposalException = disposalException };
        await using var scope = await SqliteScope.CreateAsync(interceptor);
        Exception? thrown = null;

        try
        {
            await scope.CreateUnitOfWork().ExecuteInTransactionAsync(_ => Task.FromResult(1));
        }
        catch (Exception exception)
        {
            thrown = exception;
        }

        await Assert.That(ReferenceEquals(thrown, disposalException)).IsTrue();
    }

    [Test]
    public async Task UnitOfWorkDisposal_StillDisposesContextWhenTransactionDisposalFails()
    {
        var disposalException = new InvalidOperationException("transaction disposal failed");
        var interceptor = new TransactionFailureInterceptor
        {
            DisposalException = disposalException,
            FailSynchronousDisposal = true
        };
        await using var scope = await SqliteScope.CreateAsync(interceptor);
        var unitOfWork = scope.CreateUnitOfWork();
        await unitOfWork.BeginTransactionAsync();
        Exception? thrown = null;
        Exception? contextException = null;

        try
        {
            unitOfWork.Dispose();
        }
        catch (Exception exception)
        {
            thrown = exception;
        }
        try
        {
            await scope.Context.Rows.CountAsync();
        }
        catch (Exception exception)
        {
            contextException = exception;
        }

        await Assert.That(ReferenceEquals(thrown, disposalException)).IsTrue();
        await Assert.That(contextException is ObjectDisposedException).IsTrue();
        unitOfWork.Dispose();
    }

    private sealed class TransactionFailureInterceptor : DbTransactionInterceptor
    {
        public bool Enabled { get; set; }
        public Exception? CommitException { get; init; }
        public Exception? RollbackException { get; init; }
        public Exception? DisposalException { get; init; }
        public bool FailSynchronousDisposal { get; init; }
        public int RollbackCount { get; private set; }
        public CancellationToken RollbackToken { get; private set; }

        public override ValueTask<DbTransaction> TransactionStartedAsync(
            DbConnection connection,
            TransactionEndEventData eventData,
            DbTransaction result,
            CancellationToken cancellationToken = default) =>
            ValueTask.FromResult<DbTransaction>(Enabled && DisposalException != null
                ? new FailingDisposeTransaction(result, DisposalException, FailSynchronousDisposal)
                : result);

        public override ValueTask<InterceptionResult> TransactionCommittingAsync(
            DbTransaction transaction,
            TransactionEventData eventData,
            InterceptionResult result,
            CancellationToken cancellationToken = default) =>
            !Enabled || CommitException == null ? ValueTask.FromResult(result) : throw CommitException;

        public override ValueTask<InterceptionResult> TransactionRollingBackAsync(
            DbTransaction transaction,
            TransactionEventData eventData,
            InterceptionResult result,
            CancellationToken cancellationToken = default)
        {
            if (!Enabled)
            {
                return ValueTask.FromResult(result);
            }
            RollbackCount++;
            RollbackToken = cancellationToken;
            return RollbackException == null ? ValueTask.FromResult(result) : throw RollbackException;
        }
    }

    private sealed class FailingDisposeTransaction(
        DbTransaction transaction,
        Exception disposalException,
        bool failSynchronousDisposal) : DbTransaction
    {
        public override System.Data.IsolationLevel IsolationLevel => transaction.IsolationLevel;
        protected override DbConnection? DbConnection => transaction.Connection;

        public override void Commit() => transaction.Commit();
        public override Task CommitAsync(CancellationToken cancellationToken = default) => transaction.CommitAsync(cancellationToken);
        public override void Rollback() => transaction.Rollback();
        public override Task RollbackAsync(CancellationToken cancellationToken = default) => transaction.RollbackAsync(cancellationToken);

        public override async ValueTask DisposeAsync()
        {
            await transaction.DisposeAsync();
            throw disposalException;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                transaction.Dispose();
            }
            base.Dispose(disposing);
            if (disposing && failSynchronousDisposal)
            {
                throw disposalException;
            }
        }
    }

    private sealed class SqliteScope : IAsyncDisposable
    {
        private readonly SqliteConnection _connection;

        public TransactionProbeDbContext Context { get; }

        private SqliteScope(SqliteConnection connection, TransactionProbeDbContext context)
        {
            _connection = connection;
            Context = context;
        }

        public static async Task<SqliteScope> CreateAsync(IInterceptor? interceptor = null)
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();

            var optionsBuilder = new DbContextOptionsBuilder<TransactionProbeDbContext>()
                .UseSqlite(connection);
            if (interceptor != null)
            {
                optionsBuilder.AddInterceptors(interceptor);
            }
            var options = optionsBuilder.Options;

            var context = new TransactionProbeDbContext(options);
            await context.Database.EnsureCreatedAsync();
            if (interceptor is TransactionFailureInterceptor failureInterceptor)
            {
                failureInterceptor.Enabled = true;
            }

            return new SqliteScope(connection, context);
        }

        public UnitOfWork CreateUnitOfWork() =>
            new(Context, NullLogger<RawSqlExecutor>.Instance, new NoOpBulkInsertService());

        public async ValueTask DisposeAsync()
        {
            await Context.DisposeAsync();
            await _connection.DisposeAsync();
        }
    }

    private sealed class TransactionProbeDbContext(DbContextOptions<TransactionProbeDbContext> options)
        : DbContext(options)
    {
        public DbSet<TransactionProbeRow> Rows => Set<TransactionProbeRow>();
    }

    private sealed class TransactionProbeRow
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;
    }

    private sealed class NoOpBulkInsertService : IBulkInsertService
    {
        public Task BulkInsertAsync<T>(
            IEnumerable<T> entities,
            BulkInsertOptions? options = null,
            CancellationToken cancellationToken = default)
            where T : class => Task.CompletedTask;
    }
}
