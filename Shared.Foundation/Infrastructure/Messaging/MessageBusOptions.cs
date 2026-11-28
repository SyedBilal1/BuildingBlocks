namespace Shared.Foundation.Infrastructure.Messaging;

/// <summary>
/// Configuration options controlling how the message bus transport is wired up.
/// Bound from the "MessageBus" configuration section.
/// </summary>
public sealed class MessageBusOptions
{
    /// <summary>
    /// The configuration section name used to bind these options.
    /// </summary>
    public const string SectionName = "MessageBus";

    /// <summary>
    /// The transport to use. Supported values are AzureServiceBus and InMemory.
    /// InMemory is reserved for isolated tests; deployed configurations use AzureServiceBus.
    /// </summary>
    public string Transport { get; set; } = "InMemory";

    /// <summary>
    /// Azure Service Bus connection string. The local emulator uses a connection string;
    /// cloud deployments normally use FullyQualifiedNamespace and managed identity.
    /// </summary>
    public string? ConnectionString { get; set; }

    /// <summary>Azure namespace used with managed identity when no connection string is supplied.</summary>
    public string? FullyQualifiedNamespace { get; set; }

    /// <summary>
    /// Optional prefix applied to endpoint (queue) names to isolate environments.
    /// </summary>
    public string? EndpointPrefix { get; set; }

    public string ResolveQueueName(string destination)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(destination);
        var queueName = destination.Trim();
        if (queueName.StartsWith("queue:", StringComparison.OrdinalIgnoreCase))
            queueName = queueName["queue:".Length..];

        var prefix = EndpointPrefix?.Trim().Trim('-');
        if (string.IsNullOrWhiteSpace(prefix)
            || queueName.StartsWith($"{prefix}-", StringComparison.OrdinalIgnoreCase))
            return queueName;

        return $"{prefix}-{queueName}";
    }
}
