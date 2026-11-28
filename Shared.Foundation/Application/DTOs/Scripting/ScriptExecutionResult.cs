namespace Shared.Foundation.Application.DTOs.Scripting;

/// <summary>
/// Standard result model for script execution.
/// </summary>
public class ScriptExecutionResult : IScriptExecutionResult
{
    /// <summary>
    /// Gets or sets a value indicating whether the script execution succeeded.
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Gets or sets the normalized script execution status.
    /// </summary>
    public ScriptExecutionStatus Status { get; set; }

    /// <summary>
    /// Gets or sets the optional standard output or success message.
    /// </summary>
    public string? Output { get; set; }

    /// <summary>
    /// Gets or sets the optional error output or failure message.
    /// </summary>
    public string? Error { get; set; }

    /// <summary>
    /// Gets or sets the optional process or runtime-specific exit code.
    /// </summary>
    public int? ExitCode { get; set; }

    /// <summary>
    /// Gets or sets the execution duration.
    /// </summary>
    public TimeSpan Duration { get; set; }

    /// <summary>
    /// Gets or sets the time execution started.
    /// </summary>
    public DateTimeOffset StartedAt { get; set; }

    /// <summary>
    /// Gets or sets the time execution completed.
    /// </summary>
    public DateTimeOffset CompletedAt { get; set; }

    /// <summary>
    /// Gets or sets the optional correlation identifier associated with the request.
    /// </summary>
    public string? CorrelationId { get; set; }

    /// <summary>
    /// Gets or sets optional structured data produced by the script execution implementation.
    /// </summary>
    public IReadOnlyDictionary<string, object?>? Data { get; set; }
}