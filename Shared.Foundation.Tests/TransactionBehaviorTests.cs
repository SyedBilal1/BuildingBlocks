using System.Data.Common;
using MediatR;
using Microsoft.EntityFrameworkCore.Storage;
using Shared.Foundation.Application.Behaviors;
using Shared.Foundation.Application.Interfaces.CQRS;
using Shared.Foundation.Application.Interfaces.Logging;
using Shared.Foundation.Application.Interfaces.Persistence;
using Shared.Foundation.Application.Interfaces.RawSql;
using Shared.Foundation.Application.Interfaces.Repositories;
using Shared.Foundation.Application.Interfaces.UnitOfWork;

namespace Shared.Foundation.Tests;

public sealed class TransactionBehaviorTests
{
    [Test]
    public async Task Handle_WrapsNonGenericCommandInTransaction()
    {
        var unitOfWork = new RecordingUnitOfWork();
        var behavior = new TransactionBehavior<NonGenericCommand, Unit>(
            new NoOpApplicationLogger<TransactionBehavior<NonGenericCommand, Unit>>(),
            unitOfWork);

        var response = await behavior.Handle(
            new NonGenericCommand(),
            _ => Task.FromResult(Unit.Value),
            CancellationToken.None);

        await Assert.That(response).IsEqualTo(Unit.Value);
        await Assert.That(unitOfWork.BeginCount).IsEqualTo(1);
        await Assert.That(unitOfWork.CommitCount).IsEqualTo(1);
        await Assert.That(unitOfWork.RollbackCount).IsEqualTo(0);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Handle_FailurePropagatesWithoutLoggingSuccessfulCommit(bool failCommit)
    {
        var exception = new InvalidOperationException("transaction failed");
        var unitOfWork = new RecordingUnitOfWork { CommitException = failCommit ? exception : null };
        var logger = new NoOpApplicationLogger<TransactionBehavior<NonGenericCommand, Unit>>();
        var behavior = new TransactionBehavior<NonGenericCommand, Unit>(logger, unitOfWork);
        Exception? thrown = null;

        try
        {
            await behavior.Handle(
                new NonGenericCommand(),
                _ => failCommit ? Task.FromResult(Unit.Value) : Task.FromException<Unit>(exception),
                CancellationToken.None);
        }
        catch (Exception caught)
        {
            thrown = caught;
        }

        await Assert.That(ReferenceEquals(thrown, exception)).IsTrue();
        await Assert.That(unitOfWork.RollbackCount).IsEqualTo(1);
        await Assert.That(logger.Messages.Any(message => message.StartsWith("Committed", StringComparison.Ordinal))).IsFalse();
    }

    private sealed record NonGenericCommand : ICommand;

    private sealed class RecordingUnitOfWork : IUnitOfWork
    {
        public Exception? CommitException { get; init; }
        public int BeginCount { get; private set; }

        public int CommitCount { get; private set; }

        public int RollbackCount { get; private set; }

        public IRawSqlExecutor RawSql => throw new NotSupportedException();

        public IBulkInsertService BulkInsert => throw new NotSupportedException();

        public IGenericRepository<T> Repository<T>() where T : class => throw new NotSupportedException();

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(0);

        public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
        {
            BeginCount++;
            return Task.FromResult<IDbContextTransaction>(new RecordingDbContextTransaction());
        }

        public async Task<TResponse> ExecuteInTransactionAsync<TResponse>(
            Func<CancellationToken, Task<TResponse>> operation,
            CancellationToken cancellationToken = default)
        {
            BeginCount++;

            try
            {
                var response = await operation(cancellationToken);
                if (CommitException != null)
                {
                    throw CommitException;
                }
                CommitCount++;
                return response;
            }
            catch
            {
                RollbackCount++;
                throw;
            }
        }

        public Task<IUnitOfWorkTransaction> BeginTransactionWithAdapterAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task CommitTransactionAsync(CancellationToken cancellationToken = default)
        {
            CommitCount++;
            return Task.CompletedTask;
        }

        public Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
        {
            RollbackCount++;
            return Task.CompletedTask;
        }

        public void Dispose()
        {
        }
    }

    private sealed class RecordingDbContextTransaction : IDbContextTransaction
    {
        public Guid TransactionId { get; } = Guid.NewGuid();

        public bool SupportsSavepoints => false;

        public DbTransaction GetDbTransaction() => throw new NotSupportedException();

        public void Commit()
        {
        }

        public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public void Rollback()
        {
        }

        public Task RollbackAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public void CreateSavepoint(string name) => throw new NotSupportedException();

        public Task CreateSavepointAsync(string name, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public void RollbackToSavepoint(string name) => throw new NotSupportedException();

        public Task RollbackToSavepointAsync(string name, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public void ReleaseSavepoint(string name) => throw new NotSupportedException();

        public Task ReleaseSavepointAsync(string name, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public void Dispose()
        {
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class NoOpApplicationLogger<T> : IApplicationLogger<T>
    {
        public List<string> Messages { get; } = new();
        public IDisposable BeginScope(IReadOnlyDictionary<string, object?> state) => new Scope();

        public void LogTrace(string message, IReadOnlyDictionary<string, object?>? state = null, params object[] args)
        {
        }

        public void LogDebug(string message, IReadOnlyDictionary<string, object?>? state = null, params object[] args)
        {
        }

        public void LogInformation(string message, IReadOnlyDictionary<string, object?>? state = null, params object[] args)
        {
            Messages.Add(message);
        }

        public void LogWarning(string message, IReadOnlyDictionary<string, object?>? state = null, params object[] args)
        {
        }

        public void LogError(string message, IReadOnlyDictionary<string, object?>? state = null, params object[] args)
        {
        }

        public void LogError(Exception exception, string message, IReadOnlyDictionary<string, object?>? state = null, params object[] args)
        {
        }

        public void LogCritical(Exception exception, string message, IReadOnlyDictionary<string, object?>? state = null, params object[] args)
        {
        }

        private sealed class Scope : IDisposable
        {
            public void Dispose()
            {
            }
        }
    }
}