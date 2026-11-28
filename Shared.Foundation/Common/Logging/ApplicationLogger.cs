namespace Shared.Foundation.Common.Logging;

/// <summary>
/// Default application logger that enriches log entries with correlation identifiers
/// and optional structured context while delegating to the underlying <see cref="ILogger{TCategoryName}"/>.
/// </summary>
/// <typeparam name="T">The source type being logged.</typeparam>
public class ApplicationLogger<T> : IApplicationLogger<T>
{
    private readonly ILogger<T> _logger;
    private readonly IHttpContextAccessor? _httpContextAccessor;

    public ApplicationLogger(ILogger<T> logger, IHttpContextAccessor? httpContextAccessor = null)
    {
        _logger = logger;
        _httpContextAccessor = httpContextAccessor;
    }

    public IDisposable BeginScope(IReadOnlyDictionary<string, object?> state)
    {
        return _logger.BeginScope(state) ?? NullScope.Instance;
    }

    public void LogTrace(string message, IReadOnlyDictionary<string, object?>? state = null, params object[] args)
        => Log(LogLevel.Trace, message, null, state, args);

    public void LogDebug(string message, IReadOnlyDictionary<string, object?>? state = null, params object[] args)
        => Log(LogLevel.Debug, message, null, state, args);

    public void LogInformation(string message, IReadOnlyDictionary<string, object?>? state = null, params object[] args)
        => Log(LogLevel.Information, message, null, state, args);

    public void LogWarning(string message, IReadOnlyDictionary<string, object?>? state = null, params object[] args)
        => Log(LogLevel.Warning, message, null, state, args);

    public void LogError(string message, IReadOnlyDictionary<string, object?>? state = null, params object[] args)
        => Log(LogLevel.Error, message, null, state, args);

    public void LogError(Exception exception, string message, IReadOnlyDictionary<string, object?>? state = null, params object[] args)
        => Log(LogLevel.Error, message, exception, state, args);

    public void LogCritical(Exception exception, string message, IReadOnlyDictionary<string, object?>? state = null, params object[] args)
        => Log(LogLevel.Critical, message, exception, state, args);

    private void Log(LogLevel level, string message, Exception? exception, IReadOnlyDictionary<string, object?>? state, params object[] args)
    {
        var scopeState = BuildScope(state);

        using var _ = _logger.BeginScope(scopeState);
        _logger.Log(level, exception, message, args);
    }

    private IReadOnlyDictionary<string, object?> BuildScope(IReadOnlyDictionary<string, object?>? state)
    {
        var traceId = _httpContextAccessor?.HttpContext?.TraceIdentifier;

        if (string.IsNullOrWhiteSpace(traceId))
        {
            traceId = Activity.Current?.Id ?? Guid.NewGuid().ToString("N");
        }

        var scope = new Dictionary<string, object?>
        {
            ["TraceId"] = traceId
        };

        if (state != null)
        {
            foreach (var pair in state)
            {
                scope[pair.Key] = pair.Value;
            }
        }

        return scope;
    }

    private sealed class NullScope : IDisposable
    {
        public static readonly NullScope Instance = new();

        public void Dispose()
        {
            // Intentionally no-op
        }
    }
}
