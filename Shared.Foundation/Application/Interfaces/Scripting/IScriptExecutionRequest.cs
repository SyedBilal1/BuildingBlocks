namespace Shared.Foundation.Application.Interfaces.Scripting;

/// <summary>
/// Describes a request to execute a named script with optional parameters and metadata.
/// </summary>
public interface IScriptExecutionRequest
{
    /// <summary>
    /// Gets the registered or implementation-specific script name.
    /// </summary>
    string ScriptName { get; }

    /// <summary>
    /// Gets the parameters passed to the script execution implementation.
    /// </summary>
    IReadOnlyDictionary<string, object?> Parameters { get; }

    /// <summary>
    /// Gets the optional execution timeout. Interpretation is implementation-specific.
    /// </summary>
    TimeSpan? Timeout { get; }

    /// <summary>
    /// Gets the optional correlation identifier for logs, traces, or downstream systems.
    /// </summary>
    string? CorrelationId { get; }

    /// <summary>
    /// Gets the optional user, service, or process that requested execution.
    /// </summary>
    string? RequestedBy { get; }

    /// <summary>
    /// Gets optional implementation-specific metadata.
    /// </summary>
    IReadOnlyDictionary<string, string>? Metadata { get; }
}