namespace Shared.Foundation.Infrastructure.Caching.KeyBuilders;

/// <summary>
/// Default implementation of cache key builder with project and environment isolation.
/// </summary>
public class CacheKeyBuilder : ICacheKeyBuilder
{
    private readonly RedisOptions _options;
    private readonly string _baseNamespace;

    public CacheKeyBuilder(IOptions<RedisOptions> options)
    {
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        
        // Build base namespace: {ProjectName}:{Environment}
        _baseNamespace = $"{_options.ProjectName}{_options.KeyDelimiter}{_options.Environment}";
    }

    public string BuildKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Key cannot be null or whitespace.", nameof(key));

        return $"{_baseNamespace}{_options.KeyDelimiter}{key}";
    }

    public string BuildKey(params string[] segments)
    {
        if (segments == null || segments.Length == 0)
            throw new ArgumentException("At least one segment must be provided.", nameof(segments));

        if (segments.Any(s => string.IsNullOrWhiteSpace(s)))
            throw new ArgumentException("Segments cannot contain null or whitespace values.", nameof(segments));

        var combinedSegments = string.Join(_options.KeyDelimiter, segments);
        return $"{_baseNamespace}{_options.KeyDelimiter}{combinedSegments}";
    }

    public string BuildPattern(string pattern)
    {
        if (string.IsNullOrWhiteSpace(pattern))
            throw new ArgumentException("Pattern cannot be null or whitespace.", nameof(pattern));

        return $"{_baseNamespace}{_options.KeyDelimiter}{pattern}";
    }
}
