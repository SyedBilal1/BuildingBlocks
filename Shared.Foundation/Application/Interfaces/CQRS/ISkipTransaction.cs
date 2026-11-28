namespace Shared.Foundation.Application.Interfaces.CQRS;

/// <summary>
/// Marker interface to opt out of the TransactionBehavior pipeline.
/// Apply to commands that must not be wrapped in the automatic Unit of Work transaction.
/// </summary>
public interface ISkipTransaction
{
}
