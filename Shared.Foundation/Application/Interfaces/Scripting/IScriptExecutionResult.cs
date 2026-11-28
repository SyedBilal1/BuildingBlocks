namespace Shared.Foundation.Application.Interfaces.Scripting;

/// <summary>
/// Describes the standardized result of a script execution request.
/// </summary>
public interface IScriptExecutionResult
{
    /// <summary>
    /// Gets a value indicating whether the script execution succeeded.
    /// </summary>
    bool Success { get; }

    /// <summary>
    /// Gets the normalized script execution status.
    /// </summary>
    ScriptExecutionStatus Status { get; }

    /// <summary>
    /// Gets the optional standard output or success message.
    /// </summary>
    string? Output { get; }

    /// <summary>
    /// Gets the optional error output or failure message.
    /// </summary>
    string? Error { get; }

    /// <summary>
    /// Gets the optional process or runtime-specific exit code.
    /// </summary>
    int? ExitCode { get; }

    /// <summary>
    /// Gets the execution duration.
    /// </summary>
    TimeSpan Duration { get; }

    /// <summary>
    /// Gets the time execution started.
    /// </summary>
    DateTimeOffset StartedAt { get; }

    /// <summary>
    /// Gets the time execution completed.
    /// </summary>
    DateTimeOffset CompletedAt { get; }

    /// <summary>
    /// Gets the optional correlation identifier associated with the request.
    /// </summary>
    string? CorrelationId { get; }

    /// <summary>
    /// Gets optional structured data produced by the script execution implementation.
    /// </summary>
    IReadOnlyDictionary<string, object?>? Data { get; }
}