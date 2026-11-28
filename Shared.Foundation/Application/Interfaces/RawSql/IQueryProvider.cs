namespace Shared.Foundation.Application.Interfaces.RawSql;

/// <summary>
/// Provides centralized storage and retrieval of raw SQL queries.
/// This interface promotes query reusability, versioning, and testability by
/// decoupling query strings from business logic.
/// </summary>
/// <remarks>
/// <para><strong>Design Philosophy:</strong></para>
/// <para>SQL queries are treated as first-class assets that should be:</para>
/// <list type="bullet">
///   <item>Centrally managed and versioned</item>
///   <item>Easy to test and validate</item>
///   <item>Reusable across multiple handlers/services</item>
///   <item>Isolated from business logic</item>
/// </list>
/// 
/// <para><strong>Implementation Strategies:</strong></para>
/// <list type="number">
///   <item><strong>In-Memory Registration:</strong> Register queries during startup via DI configuration</item>
///   <item><strong>Embedded Resources:</strong> Load queries from .sql files embedded in assembly</item>
///   <item><strong>External Files:</strong> Load queries from external .sql files or configuration</item>
///   <item><strong>Database Storage:</strong> Store queries in database for dynamic management</item>
/// </list>
/// 
/// <para><strong>Query Key Conventions:</strong></para>
/// <para>Use dot notation for hierarchical organization:</para>
/// <code>
/// "Medallion.Bronze.InsertClaims"
/// "Medallion.Silver.DeleteBySegment"
/// "Analytics.Reports.MonthlySummary"
/// </code>
/// </remarks>
public interface IQueryProvider
{
    /// <summary>
    /// Retrieves a registered SQL query by its unique key.
    /// </summary>
    /// <param name="queryKey">The unique identifier for the query.</param>
    /// <returns>The SQL query string associated with the key.</returns>
    /// <exception cref="ArgumentNullException">Thrown when queryKey is null or empty.</exception>
    /// <exception cref="KeyNotFoundException">Thrown when no query is registered with the specified key.</exception>
    /// <example>
    /// <code>
    /// var sql = _queryProvider.GetQuery("Medallion.Bronze.InsertClaims");
    /// // Returns: "INSERT INTO brnz_claims ..."
    /// </code>
    /// </example>
    string GetQuery(string queryKey);

    /// <summary>
    /// Attempts to retrieve a registered SQL query by its unique key.
    /// Returns true if found, false otherwise.
    /// </summary>
    /// <param name="queryKey">The unique identifier for the query.</param>
    /// <param name="query">The SQL query string if found, null otherwise.</param>
    /// <returns>True if the query exists; otherwise, false.</returns>
    /// <example>
    /// <code>
    /// if (_queryProvider.TryGetQuery("Optional.Query", out var sql))
    /// {
    ///     // Query exists, use it
    /// }
    /// else
    /// {
    ///     // Query not found, use default logic
    /// }
    /// </code>
    /// </example>
    bool TryGetQuery(string queryKey, out string? query);

    /// <summary>
    /// Registers a new SQL query with the specified key.
    /// If the key already exists, the query is updated.
    /// </summary>
    /// <param name="queryKey">The unique identifier for the query.</param>
    /// <param name="query">The SQL query string to register.</param>
    /// <exception cref="ArgumentNullException">Thrown when queryKey or query is null or empty.</exception>
    /// <remarks>
    /// This method is typically called during application startup to register queries.
    /// Dynamic query registration at runtime should be used cautiously and only when
    /// necessary for specific scenarios (e.g., multi-tenant query customization).
    /// </remarks>
    /// <example>
    /// <code>
    /// _queryProvider.RegisterQuery(
    ///     "Products.Insert",
    ///     "INSERT INTO Products (Name, Price) VALUES (@name, @price)"
    /// );
    /// </code>
    /// </example>
    void RegisterQuery(string queryKey, string query);

    /// <summary>
    /// Gets all registered query keys.
    /// Useful for diagnostics, testing, and query discovery.
    /// </summary>
    /// <returns>A collection of all registered query keys.</returns>
    /// <example>
    /// <code>
    /// var allKeys = _queryProvider.GetAllQueryKeys();
    /// foreach (var key in allKeys)
    /// {
    ///     Console.WriteLine($"Registered query: {key}");
    /// }
    /// </code>
    /// </example>
    IEnumerable<string> GetAllQueryKeys();

    /// <summary>
    /// Checks if a query is registered with the specified key.
    /// </summary>
    /// <param name="queryKey">The unique identifier for the query.</param>
    /// <returns>True if a query is registered with the key; otherwise, false.</returns>
    /// <example>
    /// <code>
    /// if (_queryProvider.HasQuery("Custom.Query"))
    /// {
    ///     // Query is registered
    /// }
    /// </code>
    /// </example>
    bool HasQuery(string queryKey);
}
