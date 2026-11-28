namespace Shared.Foundation.Infrastructure.Idempotency;

public sealed class RedisIdempotencyStore : IIdempotencyStore
{
    private static readonly TimeSpan DefaultExpiration = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan LockRetryDelay = TimeSpan.FromMilliseconds(50);
    private readonly StackExchange.Redis.IDatabase _database;
    private readonly ICacheKeyBuilder _keyBuilder;

    public RedisIdempotencyStore(
        IConnectionMultiplexer connectionMultiplexer,
        ICacheKeyBuilder keyBuilder,
        IOptions<RedisOptions> options)
    {
        _keyBuilder = keyBuilder;
        _database = connectionMultiplexer.GetDatabase(options.Value.Database);
    }

    public async Task<TResponse> GetOrAddAsync<TResponse>(
        string key,
        Func<CancellationToken, Task<TResponse>> factory,
        TimeSpan? expiration,
        CancellationToken cancellationToken = default)
    {
        var responseKey = _keyBuilder.BuildKey($"idempotency:{key}:response");
        var lockKey = _keyBuilder.BuildKey($"idempotency:{key}:lock");
        var expirationTime = expiration ?? DefaultExpiration;

        var cached = await GetCachedResponse<TResponse>(responseKey);
        if (cached.HasValue)
        {
            return cached.Value;
        }

        var lockToken = Guid.NewGuid().ToString("N");
        var acquired = await _database.StringSetAsync(
            lockKey,
            lockToken,
            expirationTime,
            StackExchange.Redis.When.NotExists);

        if (!acquired)
        {
            return await WaitForCommittedResponse<TResponse>(responseKey, lockKey, cancellationToken);
        }

        Exception? operationException = null;
        try
        {
            var response = await factory(cancellationToken);
            await _database.StringSetAsync(responseKey, JsonSerializer.Serialize(response), expirationTime);
            return response;
        }
        catch (Exception exception)
        {
            operationException = exception;
            await CleanupAsync(
                async () => { await _database.KeyDeleteAsync(responseKey); },
                exception,
                "Shared.Foundation.IdempotencyResponseCleanupFailure");
            throw;
        }
        finally
        {
            await CleanupAsync(
                () => ReleaseLockAsync(lockKey, lockToken),
                operationException,
                "Shared.Foundation.IdempotencyLockCleanupFailure");
        }
    }

    private static async Task CleanupAsync(
        Func<Task> cleanup,
        Exception? operationException,
        string diagnosticKey)
    {
        try
        {
            await cleanup();
        }
        catch (Exception cleanupException) when (operationException != null)
        {
            operationException.Data[diagnosticKey] = cleanupException;
        }
    }

    private async Task<Optional<TResponse>> GetCachedResponse<TResponse>(string responseKey)
    {
        var cached = await _database.StringGetAsync(responseKey);
        if (!cached.HasValue)
        {
            return Optional<TResponse>.None;
        }

        return Optional<TResponse>.Some(JsonSerializer.Deserialize<TResponse>((string)cached!)!);
    }

    private async Task<TResponse> WaitForCommittedResponse<TResponse>(
        string responseKey,
        string lockKey,
        CancellationToken cancellationToken)
    {
        while (await _database.KeyExistsAsync(lockKey))
        {
            cancellationToken.ThrowIfCancellationRequested();

            var cached = await GetCachedResponse<TResponse>(responseKey);
            if (cached.HasValue)
            {
                return cached.Value;
            }

            await Task.Delay(LockRetryDelay, cancellationToken);
        }

        var committed = await GetCachedResponse<TResponse>(responseKey);
        if (committed.HasValue)
        {
            return committed.Value;
        }

        throw new InvalidOperationException("The matching idempotent request did not complete successfully.");
    }

    private async Task ReleaseLockAsync(string lockKey, string lockToken)
    {
        const string script = "if redis.call('get', KEYS[1]) == ARGV[1] then return redis.call('del', KEYS[1]) else return 0 end";
        await _database.ScriptEvaluateAsync(script, new StackExchange.Redis.RedisKey[] { lockKey }, new StackExchange.Redis.RedisValue[] { lockToken });
    }

    private readonly record struct Optional<T>(bool HasValue, T Value)
    {
        public static Optional<T> None => new(false, default!);

        public static Optional<T> Some(T value) => new(true, value);
    }
}