namespace Shared.Foundation.Infrastructure.RawSql;

/// <summary>
/// In-memory implementation of IQueryProvider for managing raw SQL queries.
/// Thread-safe implementation using ConcurrentDictionary.
/// </summary>
public class QueryProvider : Application.Interfaces.RawSql.IQueryProvider
{
    private readonly ConcurrentDictionary<string, string> _queries;

    /// <summary>
    /// Initializes a new instance of the QueryProvider class.
    /// </summary>
    public QueryProvider()
    {
        _queries = new ConcurrentDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Initializes a new instance of the QueryProvider class with pre-registered queries.
    /// </summary>
    /// <param name="queries">Dictionary of query keys and SQL strings to register.</param>
    public QueryProvider(IDictionary<string, string> queries)
    {
        _queries = new ConcurrentDictionary<string, string>(queries, StringComparer.OrdinalIgnoreCase);
    }

    /// <inheritdoc />
    public string GetQuery(string queryKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(queryKey, nameof(queryKey));

        if (_queries.TryGetValue(queryKey, out var query))
        {
            return query;
        }

        throw new KeyNotFoundException($"Query key '{queryKey}' not found in query provider. Available keys: {string.Join(", ", GetAllQueryKeys())}");
    }

    /// <inheritdoc />
    public bool TryGetQuery(string queryKey, out string? query)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(queryKey, nameof(queryKey));

        return _queries.TryGetValue(queryKey, out query);
    }

    /// <inheritdoc />
    public void RegisterQuery(string queryKey, string query)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(queryKey, nameof(queryKey));
        ArgumentException.ThrowIfNullOrWhiteSpace(query, nameof(query));

        _queries[queryKey] = query;
    }

    /// <inheritdoc />
    public IEnumerable<string> GetAllQueryKeys()
    {
        return _queries.Keys.OrderBy(k => k);
    }

    /// <inheritdoc />
    public bool HasQuery(string queryKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(queryKey, nameof(queryKey));

        return _queries.ContainsKey(queryKey);
    }
}
