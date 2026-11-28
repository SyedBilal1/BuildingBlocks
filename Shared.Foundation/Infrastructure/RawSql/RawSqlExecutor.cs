namespace Shared.Foundation.Infrastructure.RawSql;

/// <summary>
/// Implementation of IRawSqlExecutor for executing raw SQL queries through Entity Framework Core.
/// Provides parameterization, logging, and transaction integration.
/// </summary>
public class RawSqlExecutor : IRawSqlExecutor
{
    private readonly DbContext _context;
    private readonly Application.Interfaces.RawSql.IQueryProvider? _queryProvider;
    private readonly ILogger<RawSqlExecutor> _logger;

    /// <summary>
    /// Initializes a new instance of the RawSqlExecutor class.
    /// </summary>
    /// <param name="context">The DbContext for database access.</param>
    /// <param name="logger">Logger for execution telemetry.</param>
    /// <param name="queryProvider">Optional query provider for named query execution.</param>
    public RawSqlExecutor(
        DbContext context,
        ILogger<RawSqlExecutor> logger,
        Application.Interfaces.RawSql.IQueryProvider? queryProvider = null)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _queryProvider = queryProvider;
    }

    /// <inheritdoc />
    public async Task<int> ExecuteNonQueryAsync(
        string sql,
        object? parameters = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql, nameof(sql));

        var stopwatch = Stopwatch.StartNew();
        var sqlParams = ConvertToSqlParameters(parameters);

        _logger.LogInformation(
            "Executing raw SQL: {SqlPreview} | Parameters: {ParameterCount}",
            TruncateSql(sql),
            sqlParams.Length);

        var rowsAffected = await _context.Database.ExecuteSqlRawAsync(
            sql,
            sqlParams,
            cancellationToken);

        stopwatch.Stop();

        _logger.LogInformation(
            "Raw SQL executed successfully | Rows Affected: {RowsAffected} | Duration: {DurationMs}ms",
            rowsAffected,
            stopwatch.ElapsedMilliseconds);

        return rowsAffected;
    }

    /// <inheritdoc />
    public async Task<List<TResult>> ExecuteQueryAsync<TResult>(
        string sql,
        object? parameters = null,
        CancellationToken cancellationToken = default)
        where TResult : class
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql, nameof(sql));

        var stopwatch = Stopwatch.StartNew();
        var sqlParams = ConvertToSqlParameters(parameters);

        _logger.LogInformation(
            "Executing raw SQL query: {SqlPreview} | Result Type: {ResultType} | Parameters: {ParameterCount}",
            TruncateSql(sql),
            typeof(TResult).Name,
            sqlParams.Length);

        // Use FromSqlRaw with a temporary DbSet (requires TResult to be an entity or mapped type)
        // For true flexibility, we need to use ADO.NET directly
        var results = await ExecuteQueryWithAdoNetAsync<TResult>(sql, sqlParams, cancellationToken);

        stopwatch.Stop();

        _logger.LogInformation(
            "Raw SQL query executed successfully | Rows Returned: {RowCount} | Duration: {DurationMs}ms",
            results.Count,
            stopwatch.ElapsedMilliseconds);

        return results;
    }

    /// <inheritdoc />
    public async Task<TResult?> ExecuteScalarAsync<TResult>(
        string sql,
        object? parameters = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql, nameof(sql));

        var stopwatch = Stopwatch.StartNew();
        var sqlParams = ConvertToSqlParameters(parameters);

        _logger.LogInformation(
            "Executing raw SQL scalar query: {SqlPreview} | Result Type: {ResultType} | Parameters: {ParameterCount}",
            TruncateSql(sql),
            typeof(TResult).Name,
            sqlParams.Length);

        var connection = _context.Database.GetDbConnection();
        var wasOpen = connection.State == ConnectionState.Open;

        if (!wasOpen)
        {
            await connection.OpenAsync(cancellationToken);
        }

        try
        {
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            command.CommandType = CommandType.Text;

            // Use existing transaction if available
            var transaction = _context.Database.CurrentTransaction;
            if (transaction != null)
            {
                command.Transaction = transaction.GetDbTransaction();
            }

            foreach (var param in sqlParams)
            {
                command.Parameters.Add(param);
            }

            var result = await command.ExecuteScalarAsync(cancellationToken);
            stopwatch.Stop();

            _logger.LogInformation(
                "Raw SQL scalar query executed successfully | Duration: {DurationMs}ms",
                stopwatch.ElapsedMilliseconds);

            if (result == null || result == DBNull.Value)
            {
                return default;
            }

            return (TResult)Convert.ChangeType(result, typeof(TResult));
        }
        finally
        {
            if (!wasOpen && connection.State == ConnectionState.Open)
            {
                await connection.CloseAsync();
            }
        }
    }

    /// <inheritdoc />
    public async Task<int> ExecuteByKeyAsync(
        string queryKey,
        object? parameters = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(queryKey, nameof(queryKey));

        if (_queryProvider == null)
        {
            throw new InvalidOperationException(
                "Query provider not configured. Register IQueryProvider in DI container to use ExecuteByKeyAsync.");
        }

        var sql = _queryProvider.GetQuery(queryKey);

        _logger.LogInformation(
            "Executing raw SQL by key: {QueryKey}",
            queryKey);

        return await ExecuteNonQueryAsync(sql, parameters, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<List<TResult>> ExecuteQueryByKeyAsync<TResult>(
        string queryKey,
        object? parameters = null,
        CancellationToken cancellationToken = default)
        where TResult : class
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(queryKey, nameof(queryKey));

        if (_queryProvider == null)
        {
            throw new InvalidOperationException(
                "Query provider not configured. Register IQueryProvider in DI container to use ExecuteQueryByKeyAsync.");
        }

        var sql = _queryProvider.GetQuery(queryKey);

        _logger.LogInformation(
            "Executing raw SQL query by key: {QueryKey}",
            queryKey);

        return await ExecuteQueryAsync<TResult>(sql, parameters, cancellationToken);
    }

    #region Private Helper Methods

    /// <summary>
    /// Converts anonymous object or dictionary to SQL parameters.
    /// </summary>
    private SqlParameter[] ConvertToSqlParameters(object? parameters)
    {
        if (parameters == null)
        {
            return Array.Empty<SqlParameter>();
        }

        if (parameters is SqlParameter[] sqlParams)
        {
            return sqlParams;
        }

        if (parameters is IDictionary<string, object> dictionary)
        {
            return dictionary
                .Select(kvp => new SqlParameter($"@{kvp.Key.TrimStart('@')}", kvp.Value ?? DBNull.Value))
                .ToArray();
        }

        // Assume anonymous object
        var properties = parameters.GetType().GetProperties();
        return properties
            .Select(p => new SqlParameter($"@{p.Name}", p.GetValue(parameters) ?? DBNull.Value))
            .ToArray();
    }

    /// <summary>
    /// Executes a query using ADO.NET and maps results to strongly-typed objects.
    /// </summary>
    private async Task<List<TResult>> ExecuteQueryWithAdoNetAsync<TResult>(
        string sql,
        SqlParameter[] parameters,
        CancellationToken cancellationToken)
        where TResult : class
    {
        var connection = _context.Database.GetDbConnection();
        var wasOpen = connection.State == ConnectionState.Open;

        if (!wasOpen)
        {
            await connection.OpenAsync(cancellationToken);
        }

        try
        {
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            command.CommandType = CommandType.Text;

            // Use existing transaction if available
            var transaction = _context.Database.CurrentTransaction;
            if (transaction != null)
            {
                command.Transaction = transaction.GetDbTransaction();
            }

            foreach (var param in parameters)
            {
                command.Parameters.Add(param);
            }

            using var reader = await command.ExecuteReaderAsync(cancellationToken);
            var results = new List<TResult>();

            if (!reader.HasRows)
            {
                return results;
            }

            // Get property info for mapping
            var properties = typeof(TResult).GetProperties()
                .Where(p => p.CanWrite)
                .ToDictionary(p => p.Name, StringComparer.OrdinalIgnoreCase);

            // Get column names
            var columnNames = Enumerable.Range(0, reader.FieldCount)
                .Select(i => reader.GetName(i))
                .ToList();

            while (await reader.ReadAsync(cancellationToken))
            {
                var instance = Activator.CreateInstance<TResult>();

                for (int i = 0; i < columnNames.Count; i++)
                {
                    var columnName = columnNames[i];

                    if (properties.TryGetValue(columnName, out var property))
                    {
                        var value = reader.GetValue(i);

                        if (value != DBNull.Value)
                        {
                            // Handle nullable types
                            var targetType = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
                            var convertedValue = Convert.ChangeType(value, targetType);
                            property.SetValue(instance, convertedValue);
                        }
                    }
                }

                results.Add(instance);
            }

            return results;
        }
        finally
        {
            if (!wasOpen && connection.State == ConnectionState.Open)
            {
                await connection.CloseAsync();
            }
        }
    }

    /// <summary>
    /// Truncates SQL string for logging (prevents log pollution).
    /// </summary>
    private string TruncateSql(string sql, int maxLength = 200)
    {
        if (sql.Length <= maxLength)
        {
            return sql.Replace(Environment.NewLine, " ").Trim();
        }

        return sql.Substring(0, maxLength).Replace(Environment.NewLine, " ").Trim() + "...";
    }

    #endregion
}
