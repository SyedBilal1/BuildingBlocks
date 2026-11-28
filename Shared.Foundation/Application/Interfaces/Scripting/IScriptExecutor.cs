namespace Shared.Foundation.Application.Interfaces.Scripting;

/// <summary>
/// Provides a runtime-agnostic abstraction for executing named scripts.
/// </summary>
/// <remarks>
/// Implementations are owned by consuming applications and may use any script engine,
/// external process, hosted runtime, or remote execution service appropriate for that application.
/// Shared.Foundation defines only the contract and common request/result models.
/// </remarks>
public interface IScriptExecutor
{
    /// <summary>
    /// Executes the requested script and returns a standardized result.
    /// </summary>
    /// <param name="request">The script execution request.</param>
    /// <param name="cancellationToken">Cancellation token for the operation.</param>
    /// <returns>The script execution result.</returns>
    Task<ScriptExecutionResult> ExecuteAsync(
        ScriptExecutionRequest request,
        CancellationToken cancellationToken = default);
}