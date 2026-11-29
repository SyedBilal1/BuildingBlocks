using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Shared.Foundation.Extensions;

public static class SqlServerPersistenceExtensions
{
    private const int DefaultCommandTimeoutSeconds = 120;
    private const int DefaultMaxRetryCount = 3;
    private const int DefaultMaxRetryDelaySeconds = 10;

    public static DbContextOptionsBuilder UseSharedFoundationSqlServer(
        this DbContextOptionsBuilder options,
        IConfiguration configuration,
        string connectionStringName = "DefaultConnection",
        Action<SqlServerDbContextOptionsBuilder>? configureSqlServer = null)
    {
        var connectionString = configuration.GetConnectionString(connectionStringName);
        var commandTimeoutSeconds = configuration.GetValue<int?>("Database:CommandTimeoutSeconds") ?? DefaultCommandTimeoutSeconds;
        var enableRetryOnFailure = configuration.GetValue<bool?>("Database:EnableRetryOnFailure") ?? true;
        var maxRetryCount = configuration.GetValue<int?>("Database:MaxRetryCount") ?? DefaultMaxRetryCount;
        var maxRetryDelaySeconds = configuration.GetValue<int?>("Database:MaxRetryDelaySeconds") ?? DefaultMaxRetryDelaySeconds;
        var useNetTopologySuite = configuration.GetValue<bool?>("Database:UseNetTopologySuite") ?? false;

        options.UseSqlServer(connectionString, sqlOptions =>
        {
            sqlOptions.CommandTimeout(commandTimeoutSeconds);

            if (enableRetryOnFailure)
            {
                sqlOptions.EnableRetryOnFailure(
                    maxRetryCount,
                    TimeSpan.FromSeconds(maxRetryDelaySeconds),
                    errorNumbersToAdd: null);
            }

            if (useNetTopologySuite)
            {
                sqlOptions.UseNetTopologySuite();
            }

            configureSqlServer?.Invoke(sqlOptions);
        });

        return options;
    }

    public static async Task<TResult> ExecuteInRetryableTransactionAsync<TResult>(
        this DbContext context,
        Func<IDbContextTransaction, CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken = default,
        IsolationLevel? isolationLevel = null)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(operation);

        var strategy = context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            var transaction = isolationLevel.HasValue
                ? await context.Database.BeginTransactionAsync(isolationLevel.Value, cancellationToken)
                : await context.Database.BeginTransactionAsync(cancellationToken);
            Exception? operationException = null;

            try
            {
                var result = await operation(transaction, cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return result;
            }
            catch (Exception ex)
            {
                operationException = ex;
                try
                {
                    // Request cancellation must not prevent transaction cleanup.
                    await transaction.RollbackAsync(CancellationToken.None);
                }
                catch (Exception rollbackException)
                {
                    ex.Data["Shared.Foundation.RollbackFailure"] = rollbackException;
                }
                throw;
            }
            finally
            {
                await DisposeTransactionAsync(transaction, operationException);
            }
        });
    }

    internal static async ValueTask DisposeTransactionAsync(
        IDbContextTransaction transaction,
        Exception? operationException)
    {
        try
        {
            await transaction.DisposeAsync();
        }
        catch (Exception disposalException) when (operationException != null)
        {
            operationException.Data["Shared.Foundation.TransactionDisposalFailure"] = disposalException;
        }
    }
}