using MassTransit;
using Microsoft.Extensions.Options;

namespace Shared.Foundation.Infrastructure.Messaging;

/// <summary>
/// MassTransit-backed implementation of <see cref="IMessageBus"/>. Publishes integration
/// events via <see cref="IPublishEndpoint"/> and sends commands via <see cref="ISendEndpointProvider"/>.
/// </summary>
public sealed class MassTransitMessageBus(
    IPublishEndpoint publishEndpoint,
    ISendEndpointProvider sendEndpointProvider,
    IOptions<MessageBusOptions> options,
    IApplicationLogger<MassTransitMessageBus> logger) : IMessageBus
{
    /// <inheritdoc />
    public async Task PublishAsync<TEvent>(TEvent integrationEvent, CancellationToken cancellationToken = default)
        where TEvent : class, IIntegrationEvent
    {
        ArgumentNullException.ThrowIfNull(integrationEvent);

        logger.LogInformation(
            "Publishing integration event {EventType} with id {EventId}",
            null,
            typeof(TEvent).Name,
            integrationEvent.EventId);

        await publishEndpoint.Publish(integrationEvent, cancellationToken);
    }

    /// <inheritdoc />
    public async Task SendAsync<TMessage>(TMessage message, CancellationToken cancellationToken = default)
        where TMessage : class
    {
        ArgumentNullException.ThrowIfNull(message);

        logger.LogInformation("Sending message {MessageType}", null, typeof(TMessage).Name);

        await SendAsync(typeof(TMessage).Name, message, cancellationToken);
    }

    public async Task SendAsync<TMessage>(string destination, TMessage message, CancellationToken cancellationToken = default)
        where TMessage : class
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(destination);
        ArgumentNullException.ThrowIfNull(message);
        var queueName = options.Value.ResolveQueueName(destination);
        var endpoint = await sendEndpointProvider.GetSendEndpoint(new Uri($"queue:{queueName}"));
        logger.LogInformation("Sending message {MessageType} to {Destination}", null, typeof(TMessage).Name, queueName);
        await endpoint.Send(message, cancellationToken);
    }
}
