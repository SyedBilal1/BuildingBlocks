namespace Shared.Foundation.Application.DTOs.Scripting;

/// <summary>
/// Standard request model for script execution.
/// </summary>
public class ScriptExecutionRequest : IScriptExecutionRequest
{
    /// <summary>
    /// Gets or sets the registered or implementation-specific script name. This value is required.
    /// </summary>
    public required string ScriptName { get; set; }

    /// <summary>
    /// Gets or sets the parameters passed to the script execution implementation.
    /// Defaults to an empty dictionary.
    /// </summary>
    public IReadOnlyDictionary<string, object?> Parameters { get; set; } = new Dictionary<string, object?>();

    /// <summary>
    /// Gets or sets the optional execution timeout. Interpretation is implementation-specific.
    /// </summary>
    public TimeSpan? Timeout { get; set; }

    /// <summary>
    /// Gets or sets the optional correlation identifier for logs, traces, or downstream systems.
    /// </summary>
    public string? CorrelationId { get; set; }

    /// <summary>
    /// Gets or sets the optional user, service, or process that requested execution.
    /// </summary>
    public string? RequestedBy { get; set; }

    /// <summary>
    /// Gets or sets optional implementation-specific metadata.
    /// </summary>
    public IReadOnlyDictionary<string, string>? Metadata { get; set; }
}