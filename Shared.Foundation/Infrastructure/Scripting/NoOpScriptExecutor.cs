namespace Shared.Foundation.Infrastructure.Scripting;

/// <summary>
/// No-operation implementation of IScriptExecutor for tests, placeholders, and services
/// that need architectural consistency without actual script execution.
/// </summary>
public class NoOpScriptExecutor : IScriptExecutor
{
    /// <inheritdoc />
    public Task<ScriptExecutionResult> ExecuteAsync(
        ScriptExecutionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.ScriptName, nameof(request.ScriptName));

        var startedAt = DateTimeOffset.UtcNow;
        var stopwatch = Stopwatch.StartNew();
        stopwatch.Stop();

        var result = new ScriptExecutionResult
        {
            Success = true,
            Status = ScriptExecutionStatus.Succeeded,
            Output = "No-op script execution completed.",
            Error = null,
            ExitCode = 0,
            Duration = stopwatch.Elapsed,
            StartedAt = startedAt,
            CompletedAt = DateTimeOffset.UtcNow,
            CorrelationId = request.CorrelationId
        };

        return Task.FromResult(result);
    }
}