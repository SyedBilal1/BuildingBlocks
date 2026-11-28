namespace Shared.Foundation.Application.Interfaces.CQRS;

public interface IIdempotencyStore
{
    Task<TResponse> GetOrAddAsync<TResponse>(
        string key,
        Func<CancellationToken, Task<TResponse>> factory,
        TimeSpan? expiration,
        CancellationToken cancellationToken = default);
}