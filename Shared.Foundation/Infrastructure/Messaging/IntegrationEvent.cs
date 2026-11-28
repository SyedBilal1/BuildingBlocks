namespace Shared.Foundation.Infrastructure.Messaging;

/// <summary>
/// Base record for integration events providing default identity and timestamp values.
/// Inherit from this record to define concrete integration events.
/// </summary>
public abstract record IntegrationEvent : IIntegrationEvent
{
    /// <inheritdoc />
    public Guid EventId { get; init; } = Guid.NewGuid();

    /// <inheritdoc />
    public DateTime OccurredOnUtc { get; init; } = DateTime.UtcNow;
}
