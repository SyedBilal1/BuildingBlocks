namespace Shared.Foundation.Extensions;

/// <summary>
/// Extension methods for registering raw SQL execution services.
/// </summary>
public static class RawSqlServiceExtensions
{
    /// <summary>
    /// Registers the query provider with pre-configured queries.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Action to configure query registrations.</param>
    /// <returns>The service collection for method chaining.</returns>
    /// <remarks>
    /// <para>This method should be called during application startup to register all raw SQL queries
    /// used by your application. Queries are identified by unique keys and can be executed via
    /// IRawSqlExecutor.ExecuteByKeyAsync().</para>
    /// 
    /// <para><strong>Best Practices:</strong></para>
    /// <list type="bullet">
    ///   <item>Use hierarchical naming (e.g., "Module.Operation.Action")</item>
    ///   <item>Keep queries in constants or resource files</item>
    ///   <item>Version queries if they change over time</item>
    ///   <item>Document parameters required for each query</item>
    /// </list>
    /// </remarks>
    /// <example>
    /// <code>
    /// services.AddQueryProvider(provider =>
    /// {
    ///     provider.RegisterQuery(
    ///         "Medallion.Bronze.InsertClaims",
    ///         "INSERT INTO brnz_claims (...) SELECT ... WHERE sbmsn_id = @submissionId"
    ///     );
    ///     
    ///     provider.RegisterQuery(
    ///         "Medallion.Silver.DeleteBySegment",
    ///         "DELETE FROM slvr_claims WHERE rating_segment_id = @segmentId"
    ///     );
    /// });
    /// </code>
    /// </example>
    public static IServiceCollection AddQueryProvider(
        this IServiceCollection services,
        Action<Application.Interfaces.RawSql.IQueryProvider> configure)
    {
        var queryProvider = new QueryProvider();
        configure(queryProvider);

        services.AddSingleton<Application.Interfaces.RawSql.IQueryProvider>(queryProvider);

        return services;
    }

    /// <summary>
    /// Registers the query provider with queries loaded from a dictionary.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="queries">Dictionary of query keys and SQL strings.</param>
    /// <returns>The service collection for method chaining.</returns>
    /// <remarks>
    /// Useful when loading queries from configuration files, embedded resources, or external sources.
    /// </remarks>
    /// <example>
    /// <code>
    /// var queries = new Dictionary&lt;string, string&gt;
    /// {
    ///     ["Products.GetAll"] = "SELECT * FROM Products",
    ///     ["Products.Insert"] = "INSERT INTO Products (Name, Price) VALUES (@name, @price)"
    /// };
    /// 
    /// services.AddQueryProvider(queries);
    /// </code>
    /// </example>
    public static IServiceCollection AddQueryProvider(
        this IServiceCollection services,
        IDictionary<string, string> queries)
    {
        var queryProvider = new QueryProvider(queries);
        services.AddSingleton<Application.Interfaces.RawSql.IQueryProvider>(queryProvider);

        return services;
    }

    /// <summary>
    /// Registers an empty query provider. Queries can be registered dynamically at runtime.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for method chaining.</returns>
    /// <remarks>
    /// Use this when queries will be registered dynamically or loaded from external sources after startup.
    /// Not recommended for most scenarios - prefer static query registration for better maintainability.
    /// </remarks>
    public static IServiceCollection AddQueryProvider(this IServiceCollection services)
    {
        services.AddSingleton<Application.Interfaces.RawSql.IQueryProvider, QueryProvider>();
        return services;
    }
}
