namespace Shared.Foundation.Application.Interfaces.RawSql;

/// <summary>
/// Provides abstraction for executing raw SQL queries with proper parameterization,
/// logging, and transaction support. This interface is designed for scenarios where
/// EF Core LINQ queries are insufficient or impractical (bulk operations, complex joins,
/// database-specific features, performance optimization).
/// </summary>
/// <remarks>
/// <para><strong>When to Use Raw SQL:</strong></para>
/// <list type="bullet">
///   <item>Bulk INSERT/UPDATE/DELETE operations with complex business rules</item>
///   <item>Data transformation across medallion architecture layers (Raw → Bronze → Silver)</item>
///   <item>Complex multi-table joins with dynamic criteria</item>
///   <item>Database-specific optimizations (CTEs, window functions, etc.)</item>
///   <item>Performance-critical operations requiring server-side execution</item>
/// </list>
/// 
/// <para><strong>When NOT to Use Raw SQL:</strong></para>
/// <list type="bullet">
///   <item>Simple CRUD operations (use Repository pattern)</item>
///   <item>Type-safe queries available through LINQ</item>
///   <item>Operations requiring change tracking</item>
///   <item>Cross-database portable queries</item>
/// </list>
/// 
/// <para><strong>Security:</strong></para>
/// <para>Always use parameterized queries. Never use string concatenation or interpolation
/// for user input. This interface enforces parameterization to prevent SQL injection.</para>
/// 
/// <para><strong>Transaction Management:</strong></para>
/// <para>Raw SQL execution participates in Unit of Work transactions. When called within
/// a transaction scope (BeginTransactionAsync), all operations are atomic. When called
/// outside a transaction, each operation commits immediately.</para>
/// </remarks>
public interface IRawSqlExecutor
{
    /// <summary>
    /// Executes a raw SQL command (INSERT, UPDATE, DELETE) and returns the number of rows affected.
    /// </summary>
    /// <param name="sql">The SQL command to execute. Use named parameters (e.g., @param1).</param>
    /// <param name="parameters">Optional parameters as an anonymous object or dictionary.</param>
    /// <param name="cancellationToken">Cancellation token for async operation.</param>
    /// <returns>The number of rows affected by the command.</returns>
    /// <exception cref="ArgumentNullException">Thrown when sql is null or empty.</exception>
    /// <exception cref="InvalidOperationException">Thrown when query execution fails.</exception>
    /// <example>
    /// <code>
    /// var rowsAffected = await _rawSqlExecutor.ExecuteNonQueryAsync(
    ///     sql: "INSERT INTO Products (Name, Price) VALUES (@name, @price)",
    ///     parameters: new { name = "Product A", price = 100.00 },
    ///     cancellationToken: cancellationToken
    /// );
    /// </code>
    /// </example>
    Task<int> ExecuteNonQueryAsync(
        string sql,
        object? parameters = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a raw SQL query and returns strongly-typed results.
    /// </summary>
    /// <typeparam name="TResult">The type to map query results to.</typeparam>
    /// <param name="sql">The SQL query to execute. Use named parameters (e.g., @param1).</param>
    /// <param name="parameters">Optional parameters as an anonymous object or dictionary.</param>
    /// <param name="cancellationToken">Cancellation token for async operation.</param>
    /// <returns>A list of strongly-typed results.</returns>
    /// <exception cref="ArgumentNullException">Thrown when sql is null or empty.</exception>
    /// <exception cref="InvalidOperationException">Thrown when query execution fails.</exception>
    /// <remarks>
    /// Result mapping follows these rules:
    /// <list type="number">
    ///   <item>Column names match property names (case-insensitive)</item>
    ///   <item>Missing columns result in default values</item>
    ///   <item>Extra columns are ignored</item>
    ///   <item>Type conversion follows standard .NET rules</item>
    /// </list>
    /// </remarks>
    /// <example>
    /// <code>
    /// var products = await _rawSqlExecutor.ExecuteQueryAsync&lt;ProductDto&gt;(
    ///     sql: "SELECT Id, Name, Price FROM Products WHERE Price > @minPrice",
    ///     parameters: new { minPrice = 50.00 },
    ///     cancellationToken: cancellationToken
    /// );
    /// </code>
    /// </example>
    Task<List<TResult>> ExecuteQueryAsync<TResult>(
        string sql,
        object? parameters = null,
        CancellationToken cancellationToken = default)
        where TResult : class;

    /// <summary>
    /// Executes a raw SQL query and returns a single scalar value.
    /// </summary>
    /// <typeparam name="TResult">The type of the scalar result.</typeparam>
    /// <param name="sql">The SQL query to execute. Should return a single value.</param>
    /// <param name="parameters">Optional parameters as an anonymous object or dictionary.</param>
    /// <param name="cancellationToken">Cancellation token for async operation.</param>
    /// <returns>The scalar result value, or default(TResult) if no result.</returns>
    /// <exception cref="ArgumentNullException">Thrown when sql is null or empty.</exception>
    /// <exception cref="InvalidOperationException">Thrown when query execution fails or returns multiple rows/columns.</exception>
    /// <example>
    /// <code>
    /// var totalPrice = await _rawSqlExecutor.ExecuteScalarAsync&lt;decimal&gt;(
    ///     sql: "SELECT SUM(Price) FROM Products WHERE CategoryId = @categoryId",
    ///     parameters: new { categoryId = 1 },
    ///     cancellationToken: cancellationToken
    /// );
    /// </code>
    /// </example>
    Task<TResult?> ExecuteScalarAsync<TResult>(
        string sql,
        object? parameters = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a raw SQL command using a registered query key from IQueryProvider.
    /// This promotes query reusability and centralized query management.
    /// </summary>
    /// <param name="queryKey">The registered query key to execute.</param>
    /// <param name="parameters">Optional parameters as an anonymous object or dictionary.</param>
    /// <param name="cancellationToken">Cancellation token for async operation.</param>
    /// <returns>The number of rows affected by the command.</returns>
    /// <exception cref="ArgumentNullException">Thrown when queryKey is null or empty.</exception>
    /// <exception cref="KeyNotFoundException">Thrown when queryKey is not registered.</exception>
    /// <exception cref="InvalidOperationException">Thrown when query execution fails.</exception>
    /// <remarks>
    /// Query keys should be registered via IQueryProvider during application startup.
    /// This pattern improves maintainability, testability, and allows query versioning.
    /// </remarks>
    /// <example>
    /// <code>
    /// var rowsInserted = await _rawSqlExecutor.ExecuteByKeyAsync(
    ///     queryKey: "CopyBronzeToSilverClaims",
    ///     parameters: new { submissionId = 123, userId = "user@example.com" },
    ///     cancellationToken: cancellationToken
    /// );
    /// </code>
    /// </example>
    Task<int> ExecuteByKeyAsync(
        string queryKey,
        object? parameters = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a raw SQL query using a registered query key and returns strongly-typed results.
    /// </summary>
    /// <typeparam name="TResult">The type to map query results to.</typeparam>
    /// <param name="queryKey">The registered query key to execute.</param>
    /// <param name="parameters">Optional parameters as an anonymous object or dictionary.</param>
    /// <param name="cancellationToken">Cancellation token for async operation.</param>
    /// <returns>A list of strongly-typed results.</returns>
    /// <exception cref="ArgumentNullException">Thrown when queryKey is null or empty.</exception>
    /// <exception cref="KeyNotFoundException">Thrown when queryKey is not registered.</exception>
    /// <exception cref="InvalidOperationException">Thrown when query execution fails.</exception>
    Task<List<TResult>> ExecuteQueryByKeyAsync<TResult>(
        string queryKey,
        object? parameters = null,
        CancellationToken cancellationToken = default)
        where TResult : class;
}
