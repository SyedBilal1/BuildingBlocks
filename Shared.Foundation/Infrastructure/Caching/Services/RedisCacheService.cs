namespace Shared.Foundation.Infrastructure.Caching.Services;

/// <summary>
/// Redis cache service implementation with project isolation, connection pooling, and fault tolerance.
/// </summary>
public class RedisCacheService : ICacheService, IDisposable
{
    private readonly IConnectionMultiplexer _connectionMultiplexer;
    private readonly StackExchange.Redis.IDatabase _database;
    private readonly ICacheKeyBuilder _keyBuilder;
    private readonly RedisOptions _options;
    private readonly ILogger<RedisCacheService> _logger;
    private readonly JsonSerializerOptions _jsonOptions;

    public RedisCacheService(
        IConnectionMultiplexer connectionMultiplexer,
        ICacheKeyBuilder keyBuilder,
        IOptions<RedisOptions> options,
        ILogger<RedisCacheService> logger)
    {
        _connectionMultiplexer = connectionMultiplexer ?? throw new ArgumentNullException(nameof(connectionMultiplexer));
        _keyBuilder = keyBuilder ?? throw new ArgumentNullException(nameof(keyBuilder));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        _database = _connectionMultiplexer.GetDatabase(_options.Database);
        
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            WriteIndented = false
        };
    }

    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
        => (await TryGetAsync<T>(key)).Value;

    private async Task<(bool Found, T? Value)> TryGetAsync<T>(string key)
    {
        try
        {
            var namespacedKey = _keyBuilder.BuildKey(key);
            var value = await _database.StringGetAsync(namespacedKey);

            if (!value.HasValue)
            {
                _logger.LogDebug("Cache miss for key: {Key}", namespacedKey);
                return (false, default);
            }

            _logger.LogDebug("Cache hit for key: {Key}", namespacedKey);
            var cached = JsonSerializer.Deserialize<T>((string)value!, _jsonOptions);
            return (true, cached);
        }
        catch (Exception ex) when (ex is RedisException or JsonException)
        {
            _logger.LogError(ex, "Error getting cache value for key: {Key}", key);
            return (false, default);
        }
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken cancellationToken = default)
    {
        var namespacedKey = _keyBuilder.BuildKey(key);
        var serializedValue = JsonSerializer.Serialize(value, _jsonOptions);
        var expirationTime = expiration ?? _options.DefaultExpiration;

        await _database.StringSetAsync(namespacedKey, serializedValue, expirationTime);
        _logger.LogDebug("Cache set for key: {Key} with expiration: {Expiration}", namespacedKey, expirationTime);
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        var namespacedKey = _keyBuilder.BuildKey(key);
        await _database.KeyDeleteAsync(namespacedKey);
        _logger.LogDebug("Cache removed for key: {Key}", namespacedKey);
    }

    public async Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            var namespacedKey = _keyBuilder.BuildKey(key);
            return await _database.KeyExistsAsync(namespacedKey);
        }
        catch (RedisException ex)
        {
            _logger.LogError(ex, "Error checking cache existence for key: {Key}", key);
            return false;
        }
    }

    public async Task<T> GetOrCreateAsync<T>(string key, Func<Task<T>> factory, TimeSpan? expiration = null, CancellationToken cancellationToken = default)
    {
        // Try to get from cache first
        var (found, cachedValue) = await TryGetAsync<T>(key);
        if (found && cachedValue is not null)
        {
            return cachedValue;
        }

        // Cache miss - create value
        _logger.LogDebug("Cache miss for key: {Key}, executing factory", key);
        var value = await factory();

        // Store in cache
        await SetAsync(key, value, expiration, cancellationToken);

        return value;
    }

    public async Task RemoveByPatternAsync(string pattern, CancellationToken cancellationToken = default)
    {
        if (!_options.AllowAdmin)
        {
            _logger.LogWarning("Admin operations are disabled. Cannot remove by pattern: {Pattern}", pattern);
            throw new InvalidOperationException("Admin operations are disabled. Enable AllowAdmin in RedisOptions to use pattern-based operations.");
        }

        var namespacedPattern = _keyBuilder.BuildPattern(pattern);
        var server = _connectionMultiplexer.GetServer(_connectionMultiplexer.GetEndPoints().First());
        
        const int batchSize = 256;
        long removed = 0;
        await foreach (var keys in server.KeysAsync(database: _options.Database, pattern: namespacedPattern, pageSize: batchSize)
            .Chunk(batchSize).WithCancellation(cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();
            removed += await _database.KeyDeleteAsync(keys);
        }
        _logger.LogDebug("Removed {Count} keys matching pattern: {Pattern}", removed, namespacedPattern);
    }

    public async Task<bool> RefreshAsync(string key, TimeSpan expiration, CancellationToken cancellationToken = default)
    {
        try
        {
            var namespacedKey = _keyBuilder.BuildKey(key);
            var result = await _database.KeyExpireAsync(namespacedKey, expiration);
            
            if (result)
            {
                _logger.LogDebug("Refreshed expiration for key: {Key} to {Expiration}", namespacedKey, expiration);
            }
            
            return result;
        }
        catch (RedisException ex)
        {
            _logger.LogError(ex, "Error refreshing cache expiration for key: {Key}", key);
            return false;
        }
    }

    public async Task<IDictionary<string, T?>> GetManyAsync<T>(IEnumerable<string> keys, CancellationToken cancellationToken = default)
    {
        var keyList = keys.ToList();
        var namespacedKeys = keyList.Select(k => (RedisKey)_keyBuilder.BuildKey(k)).ToArray();
        
        var values = await _database.StringGetAsync(namespacedKeys);
        
        var result = new Dictionary<string, T?>();
        for (int i = 0; i < keyList.Count; i++)
        {
            if (values[i].HasValue)
            {
                result[keyList[i]] = JsonSerializer.Deserialize<T>((string)values[i]!, _jsonOptions);
            }
            else
            {
                result[keyList[i]] = default;
            }
        }
        
        _logger.LogDebug("Retrieved {Count} keys from cache", keyList.Count);
        return result;
    }

    public async Task SetManyAsync<T>(IDictionary<string, T> items, TimeSpan? expiration = null, CancellationToken cancellationToken = default)
    {
        var expirationTime = expiration ?? _options.DefaultExpiration;
        var batch = _database.CreateBatch();
        List<Task> tasks = [with(capacity: items.Count)];

        foreach (var item in items)
        {
            var namespacedKey = _keyBuilder.BuildKey(item.Key);
            var serializedValue = JsonSerializer.Serialize(item.Value, _jsonOptions);
            tasks.Add(batch.StringSetAsync(namespacedKey, serializedValue, expirationTime));
        }

        batch.Execute();
        await Task.WhenAll(tasks);
        
        _logger.LogDebug("Set {Count} keys in cache with expiration: {Expiration}", items.Count, expirationTime);
    }

    public void Dispose()
    {
        // ConnectionMultiplexer is managed by DI container and should not be disposed here
        // Only dispose if you're managing the lifecycle yourself
    }
}
