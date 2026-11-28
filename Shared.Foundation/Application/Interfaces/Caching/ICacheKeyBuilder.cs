namespace Shared.Foundation.Application.Interfaces.Caching;

/// <summary>
/// Interface for building cache keys with project and environment isolation.
/// </summary>
public interface ICacheKeyBuilder
{
    /// <summary>
    /// Builds a fully qualified cache key with namespace isolation.
    /// Format: {ProjectName}:{Environment}:{Key}
    /// </summary>
    /// <param name="key">The base cache key.</param>
    /// <returns>The namespaced cache key.</returns>
    string BuildKey(string key);

    /// <summary>
    /// Builds a cache key with additional segments.
    /// Format: {ProjectName}:{Environment}:{segment1}:{segment2}:...:{Key}
    /// </summary>
    /// <param name="segments">Key segments to combine.</param>
    /// <returns>The namespaced cache key.</returns>
    string BuildKey(params string[] segments);

    /// <summary>
    /// Builds a pattern for matching multiple keys.
    /// </summary>
    /// <param name="pattern">The pattern (e.g., "user:*").</param>
    /// <returns>The namespaced pattern.</returns>
    string BuildPattern(string pattern);
}
