namespace Shared.Foundation.Application.Behaviors;

public class IdempotencyBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IIdempotencyStore _idempotencyStore;
    private readonly ILogger<IdempotencyBehavior<TRequest, TResponse>> _logger;

    public IdempotencyBehavior(
        IIdempotencyStore idempotencyStore,
        ILogger<IdempotencyBehavior<TRequest, TResponse>> logger)
    {
        _idempotencyStore = idempotencyStore;
        _logger = logger;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (request is not IIdempotentCommand idempotentCommand || string.IsNullOrWhiteSpace(idempotentCommand.IdempotencyKey))
        {
            return await next();
        }

        var commandName = typeof(TRequest).FullName ?? typeof(TRequest).Name;
        var key = $"{commandName}:{idempotentCommand.IdempotencyKey}";

        _logger.LogDebug(
            "Applying idempotency for {CommandName} with key {IdempotencyKey}",
            typeof(TRequest).Name,
            idempotentCommand.IdempotencyKey);

        return await _idempotencyStore.GetOrAddAsync(
            key,
            _ => next(),
            idempotentCommand.IdempotencyExpiration,
            cancellationToken);
    }
}