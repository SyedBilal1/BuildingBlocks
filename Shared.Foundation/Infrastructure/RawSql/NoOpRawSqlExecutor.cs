namespace Shared.Foundation.Infrastructure.RawSql;

/// <summary>
/// No-operation implementation of IRawSqlExecutor for non-database microservices.
/// Always returns empty results without executing actual SQL queries.
/// </summary>
/// <remarks>
/// This implementation ensures architectural consistency for services that don't use
/// a database but still need IUnitOfWork for CQRS/MediatR patterns or Clean Architecture compliance.
/// </remarks>
public class NoOpRawSqlExecutor : IRawSqlExecutor
{
    /// <inheritdoc />
    /// <remarks>Always returns 0 (no rows affected).</remarks>
    public Task<int> ExecuteNonQueryAsync(
        string sql,
        object? parameters = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql, nameof(sql));
        return Task.FromResult(0);
    }

    /// <inheritdoc />
    /// <remarks>Always returns an empty list.</remarks>
    public Task<List<TResult>> ExecuteQueryAsync<TResult>(
        string sql,
        object? parameters = null,
        CancellationToken cancellationToken = default)
        where TResult : class
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql, nameof(sql));
        return Task.FromResult(new List<TResult>());
    }

    /// <inheritdoc />
    /// <remarks>Always returns default(TResult).</remarks>
    public Task<TResult?> ExecuteScalarAsync<TResult>(
        string sql,
        object? parameters = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql, nameof(sql));
        return Task.FromResult<TResult?>(default);
    }

    /// <inheritdoc />
    /// <remarks>Always returns 0 (no rows affected).</remarks>
    public Task<int> ExecuteByKeyAsync(
        string queryKey,
        object? parameters = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(queryKey, nameof(queryKey));
        return Task.FromResult(0);
    }

    /// <inheritdoc />
    /// <remarks>Always returns an empty list.</remarks>
    public Task<List<TResult>> ExecuteQueryByKeyAsync<TResult>(
        string queryKey,
        object? parameters = null,
        CancellationToken cancellationToken = default)
        where TResult : class
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(queryKey, nameof(queryKey));
        return Task.FromResult(new List<TResult>());
    }
}
