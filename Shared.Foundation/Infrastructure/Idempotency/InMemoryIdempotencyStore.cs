namespace Shared.Foundation.Infrastructure.Idempotency;

public sealed class InMemoryIdempotencyStore : IIdempotencyStore
{
    private static readonly TimeSpan DefaultExpiration = TimeSpan.FromMinutes(10);
    private readonly ConcurrentDictionary<string, IdempotencyEntry> _entries = new();

    public async Task<TResponse> GetOrAddAsync<TResponse>(
        string key,
        Func<CancellationToken, Task<TResponse>> factory,
        TimeSpan? expiration,
        CancellationToken cancellationToken = default)
    {
        RemoveExpiredEntry(key);

        var entry = _entries.GetOrAdd(
            key,
            _ => new IdempotencyEntry(
                new Lazy<Task<object?>>(
                    async () => await factory(cancellationToken),
                    LazyThreadSafetyMode.ExecutionAndPublication),
                DateTimeOffset.UtcNow.Add(expiration ?? DefaultExpiration)));

        try
        {
            var response = await entry.Response.Value;
            return (TResponse)response!;
        }
        catch
        {
            _entries.TryRemove(key, out _);
            throw;
        }
    }

    private void RemoveExpiredEntry(string key)
    {
        if (_entries.TryGetValue(key, out var entry) && entry.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            _entries.TryRemove(new KeyValuePair<string, IdempotencyEntry>(key, entry));
        }
    }

    private sealed record IdempotencyEntry(Lazy<Task<object?>> Response, DateTimeOffset ExpiresAt);
}