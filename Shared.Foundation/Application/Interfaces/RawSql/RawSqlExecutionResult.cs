namespace Shared.Foundation.Application.Interfaces.RawSql;

/// <summary>
/// Represents the result of a raw SQL execution operation with metadata
/// about the execution, including timing, row counts, and error information.
/// </summary>
/// <remarks>
/// <para>This result object provides comprehensive telemetry for raw SQL operations,
/// enabling proper logging, monitoring, and debugging of database interactions.</para>
/// 
/// <para><strong>Use Cases:</strong></para>
/// <list type="bullet">
///   <item>Performance monitoring and query optimization</item>
///   <item>Audit trails for data transformation operations</item>
///   <item>Error analysis and troubleshooting</item>
///   <item>Business logic based on execution results</item>
/// </list>
/// </remarks>
public class RawSqlExecutionResult
{
    /// <summary>
    /// Gets or sets whether the SQL execution was successful.
    /// </summary>
    public bool IsSuccess { get; set; }

    /// <summary>
    /// Gets or sets the number of rows affected by the SQL command.
    /// For SELECT queries, this is the number of rows returned.
    /// For INSERT/UPDATE/DELETE, this is the number of rows modified.
    /// </summary>
    public int RowsAffected { get; set; }

    /// <summary>
    /// Gets or sets the execution time in milliseconds.
    /// Useful for performance monitoring and query optimization.
    /// </summary>
    public long ExecutionTimeMs { get; set; }

    /// <summary>
    /// Gets or sets the SQL query that was executed.
    /// Parameters are replaced with placeholders for security.
    /// </summary>
    public string? ExecutedSql { get; set; }

    /// <summary>
    /// Gets or sets the query key if the query was executed via ExecuteByKeyAsync.
    /// </summary>
    public string? QueryKey { get; set; }

    /// <summary>
    /// Gets or sets error message if execution failed.
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Gets or sets exception details if execution failed.
    /// </summary>
    public Exception? Exception { get; set; }

    /// <summary>
    /// Gets or sets additional metadata about the execution.
    /// Can be used for custom telemetry or logging purposes.
    /// </summary>
    public Dictionary<string, object>? Metadata { get; set; }

    /// <summary>
    /// Creates a successful result.
    /// </summary>
    /// <param name="rowsAffected">Number of rows affected.</param>
    /// <param name="executionTimeMs">Execution time in milliseconds.</param>
    /// <param name="executedSql">The SQL that was executed.</param>
    /// <param name="queryKey">Optional query key if executed by key.</param>
    /// <returns>A successful execution result.</returns>
    public static RawSqlExecutionResult Success(
        int rowsAffected,
        long executionTimeMs,
        string? executedSql = null,
        string? queryKey = null)
    {
        return new RawSqlExecutionResult
        {
            IsSuccess = true,
            RowsAffected = rowsAffected,
            ExecutionTimeMs = executionTimeMs,
            ExecutedSql = executedSql,
            QueryKey = queryKey
        };
    }

    /// <summary>
    /// Creates a failed result.
    /// </summary>
    /// <param name="errorMessage">Error message describing the failure.</param>
    /// <param name="exception">The exception that occurred.</param>
    /// <param name="executionTimeMs">Execution time before failure in milliseconds.</param>
    /// <param name="executedSql">The SQL that was attempted.</param>
    /// <param name="queryKey">Optional query key if executed by key.</param>
    /// <returns>A failed execution result.</returns>
    public static RawSqlExecutionResult Failure(
        string errorMessage,
        Exception? exception = null,
        long executionTimeMs = 0,
        string? executedSql = null,
        string? queryKey = null)
    {
        return new RawSqlExecutionResult
        {
            IsSuccess = false,
            RowsAffected = 0,
            ExecutionTimeMs = executionTimeMs,
            ExecutedSql = executedSql,
            QueryKey = queryKey,
            ErrorMessage = errorMessage,
            Exception = exception
        };
    }

    /// <summary>
    /// Adds metadata to the execution result.
    /// </summary>
    /// <param name="key">Metadata key.</param>
    /// <param name="value">Metadata value.</param>
    /// <returns>The current result instance for method chaining.</returns>
    public RawSqlExecutionResult WithMetadata(string key, object value)
    {
        Metadata ??= new Dictionary<string, object>();
        Metadata[key] = value;
        return this;
    }
}
