namespace Shared.Foundation.Application.Interfaces.Messaging;

/// <summary>
/// Abstraction over the underlying message transport used to publish integration
/// events and send commands between microservices. Implemented on top of MassTransit
/// so consuming services depend on this contract rather than the transport directly.
/// </summary>
public interface IMessageBus
{
    /// <summary>
    /// Publishes an integration event to all subscribed consumers (fan-out).
    /// </summary>
    /// <typeparam name="TEvent">The integration event type.</typeparam>
    /// <param name="integrationEvent">The event instance to publish.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    Task PublishAsync<TEvent>(TEvent integrationEvent, CancellationToken cancellationToken = default)
        where TEvent : class, IIntegrationEvent;

    /// <summary>
    /// Sends a command message to a specific endpoint (point-to-point).
    /// </summary>
    /// <typeparam name="TMessage">The message type.</typeparam>
    /// <param name="message">The message instance to send.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    Task SendAsync<TMessage>(TMessage message, CancellationToken cancellationToken = default)
        where TMessage : class;

    /// <summary>Sends a command to a named queue.</summary>
    Task SendAsync<TMessage>(string destination, TMessage message, CancellationToken cancellationToken = default)
        where TMessage : class;
}
