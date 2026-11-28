namespace Shared.Foundation.Application.Interfaces.Messaging;

/// <summary>
/// Marker interface for integration events published across microservice boundaries.
/// Integration events represent facts that have already happened and are broadcast
/// to other services through the message bus.
/// </summary>
public interface IIntegrationEvent
{
    /// <summary>
    /// Gets the unique identifier of the event instance.
    /// </summary>
    Guid EventId { get; }

    /// <summary>
    /// Gets the UTC timestamp at which the event occurred.
    /// </summary>
    DateTime OccurredOnUtc { get; }
}
