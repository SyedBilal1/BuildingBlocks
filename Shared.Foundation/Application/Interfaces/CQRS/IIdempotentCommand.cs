namespace Shared.Foundation.Application.Interfaces.CQRS;

public interface IIdempotentCommand
{
    string IdempotencyKey { get; }

    TimeSpan? IdempotencyExpiration => null;
}