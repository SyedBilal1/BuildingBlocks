using Shared.Foundation.Application.Interfaces.Messaging;
using System.Text.Json;

namespace Shared.Foundation.Application.Contracts.DependencyGraph;

using MassTransit;

public enum DependencyNodeChangeKind { InputChanged, OutputCommitted }
public sealed record DependencyChangedPropertyV1(string Name, string? Column = null);

public abstract record DependencyNodeChangedV1 : IIntegrationEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime OccurredOnUtc { get; init; } = DateTime.UtcNow;
    public string SourceNodeId { get; init; } = string.Empty;
    public DependencyNodeChangeKind ChangeKind { get; init; } = DependencyNodeChangeKind.OutputCommitted;
    public int? PrgId { get; init; }
    public int? PrgPkgId { get; init; }
    public IReadOnlyDictionary<string, string> Scope { get; init; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    public IReadOnlyList<DependencyChangedPropertyV1> ChangedProperties { get; init; } = [];
    public Guid CorrelationId { get; init; }
    public Guid? CausationId { get; init; }
    public Guid? RunId { get; init; }
    public Guid? StepId { get; init; }
    public string? CalculationId { get; init; }
    public long? StaleGeneration { get; init; }
}

[EntityName("taps-pricing-dependency-node-changed-v1")]
public sealed record PricingDependencyNodeChangedV1 : DependencyNodeChangedV1;
[EntityName("taps-assumptions-dependency-node-changed-v1")]
public sealed record AssumptionsDependencyNodeChangedV1 : DependencyNodeChangedV1;
[EntityName("taps-pricinganalysis-dependency-node-changed-v1")]
public sealed record PricingAnalysisDependencyNodeChangedV1 : DependencyNodeChangedV1;

public sealed record RecalculateDependencyNodeV1
{
    public Guid CommandId { get; init; } = Guid.NewGuid();
    public Guid RunId { get; init; }
    public Guid StepId { get; init; }
    public Guid CorrelationId { get; init; }
    public int PrgPkgId { get; init; }
    public string NodeId { get; init; } = string.Empty;
    public string CalculationId { get; init; } = string.Empty;
    public long StaleGeneration { get; init; }
    public IReadOnlyDictionary<string, string> Scope { get; init; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
}

public abstract record DependencyNodeRecalculationResultV1 : IIntegrationEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime OccurredOnUtc { get; init; } = DateTime.UtcNow;
    public Guid RunId { get; init; }
    public Guid StepId { get; init; }
    public Guid CorrelationId { get; init; }
    public int PrgPkgId { get; init; }
    public string NodeId { get; init; } = string.Empty;
    public long StaleGeneration { get; init; }
}

[EntityName("taps-dependency-node-prepared-for-review-v1")]
public sealed record DependencyNodePreparedForReviewV1 : DependencyNodeRecalculationResultV1 { public string? ReviewReason { get; init; } }
[EntityName("taps-dependency-node-recalculated-v1")]
public sealed record DependencyNodeRecalculatedV1 : DependencyNodeRecalculationResultV1;
[EntityName("taps-dependency-node-recalculation-failed-v1")]
public sealed record DependencyNodeRecalculationFailedV1 : DependencyNodeRecalculationResultV1
{
    public string ErrorCode { get; init; } = string.Empty;
    public string ErrorMessage { get; init; } = string.Empty;
    public bool IsTransient { get; init; }
}

public enum DependencyCalculationPersistenceDisposition
{
    Committed,
    PreparedForReview,
    Rejected,
    Conflict
}

public sealed record DependencyCalculationContextV1
{
    public Guid RunId { get; init; }
    public Guid StepId { get; init; }
    public Guid CorrelationId { get; init; }
    public int PrgPkgId { get; init; }
    public string NodeId { get; init; } = string.Empty;
    public string CalculationId { get; init; } = string.Empty;
    public long StaleGeneration { get; init; }
    public IReadOnlyDictionary<string, string> Scope { get; init; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
}

public sealed record DependencyCalculationInputRequestV1
{
    public DependencyCalculationContextV1 Context { get; init; } = new();
    public string ContractVersion { get; init; } = "1.0";
}

public sealed record DependencyCalculationInputResponseV1
{
    public DependencyCalculationContextV1 Context { get; init; } = new();
    public string ContractVersion { get; init; } = "1.0";
    public string SourceVersion { get; init; } = string.Empty;
    public JsonElement Payload { get; init; }
}

public sealed record DependencyCalculationResultWriteRequestV1
{
    public DependencyCalculationContextV1 Context { get; init; } = new();
    public string ContractVersion { get; init; } = "1.0";
    public string SourceVersion { get; init; } = string.Empty;
    public JsonElement Result { get; init; }
}

public sealed record DependencyCalculationPersistenceAckV1
{
    public DependencyCalculationContextV1 Context { get; init; } = new();
    public string ContractVersion { get; init; } = "1.0";
    public DependencyCalculationPersistenceDisposition Disposition { get; init; }
    public Guid PersistenceEventId { get; init; }
    public string? ReviewReason { get; init; }
    public string? ErrorCode { get; init; }
    public string? ErrorMessage { get; init; }
}

// --- Configuration publication contracts ---

/// <summary>
/// Broadcast event published by TAPS.DependencyGraph on startup and on hot reload.
/// Carries the complete per-node trigger-property configuration so that owning services
/// (e.g. TAPS.Pricing) can build a registry-driven trigger cache without an HTTP call.
/// </summary>
[EntityName("taps-dependency-graph-configuration-published-v1")]
public sealed record DependencyGraphConfigurationPublishedV1 : IIntegrationEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime OccurredOnUtc { get; init; } = DateTime.UtcNow;
    public string Checksum { get; init; } = string.Empty;
    public int Version { get; init; }
    public IReadOnlyList<DependencyGraphNodeTriggerConfig> Nodes { get; init; } = [];
}

public sealed record DependencyGraphNodeTriggerConfig
{
    public string NodeId { get; init; } = string.Empty;
    public IReadOnlyList<DependencyGraphSourceBindingTriggerConfig> SourceBindings { get; init; } = [];
}

public sealed record DependencyGraphSourceBindingTriggerConfig
{
    public string Table { get; init; } = string.Empty;
    public IReadOnlyList<DependencyGraphColumnTriggerConfig> Triggers { get; init; } = [];
}

public sealed record DependencyGraphColumnTriggerConfig
{
    /// <summary>Canonical trigger name as declared in dg.config.json triggerProperties[].name.</summary>
    public string Name { get; init; } = string.Empty;
    /// <summary>Database column name as declared in dg.config.json triggerProperties[].column.</summary>
    public string Column { get; init; } = string.Empty;
    public IReadOnlyList<string> Aliases { get; init; } = [];
}

/// <summary>
/// Point-to-point command sent by a consumer service (e.g. TAPS.Pricing) to
/// request an immediate DependencyGraphConfigurationPublishedV1 broadcast.
/// Consumed by TAPS.DependencyGraph from queue taps-dependency-graph-configuration-request.
/// </summary>
public sealed record DependencyGraphConfigurationRequestV1
{
    public Guid RequestId { get; init; } = Guid.NewGuid();
    public string RequestingServiceId { get; init; } = string.Empty;
}
