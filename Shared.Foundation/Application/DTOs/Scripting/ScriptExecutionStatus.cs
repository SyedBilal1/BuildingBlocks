namespace Shared.Foundation.Application.DTOs.Scripting;

/// <summary>
/// Represents the normalized outcome of a script execution request.
/// </summary>
public enum ScriptExecutionStatus
{
    /// <summary>
    /// The script completed successfully.
    /// </summary>
    Succeeded,

    /// <summary>
    /// The script failed during execution.
    /// </summary>
    Failed,

    /// <summary>
    /// The script exceeded its configured timeout.
    /// </summary>
    TimedOut,

    /// <summary>
    /// The script execution was cancelled.
    /// </summary>
    Cancelled,

    /// <summary>
    /// The script was not registered or could not be found.
    /// </summary>
    NotFound,

    /// <summary>
    /// The script execution request failed validation.
    /// </summary>
    ValidationFailed
}