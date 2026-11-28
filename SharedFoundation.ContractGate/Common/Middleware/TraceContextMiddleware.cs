namespace Shared.Foundation.Common.Middleware;

/// <summary>
/// Establishes one HTTP trace identifier before authentication and exception handling run, and
/// makes it joinable from the service log: every log written while handling the request carries a
/// TraceId scope, and each request ends with one line naming its trace ID.
/// </summary>
/// <remarks>
/// A valid W3C <c>traceparent</c> request header supplies the trace ID; otherwise ASP.NET Core's own
/// <see cref="HttpContext.TraceIdentifier"/> is kept. The response always carries the trace ID in
/// <see cref="TraceIdHeader"/>. Register it with
/// <see cref="Extensions.TraceContextExtensions.UseSharedFoundationTraceContext"/> before
/// <see cref="Extensions.ExceptionHandlingServiceExtensions.UseSharedFoundationExceptionHandling"/>.
/// </remarks>
public sealed class TraceContextMiddleware
{
    /// <summary>The response header that carries the request's trace ID; expose it through CORS for browsers.</summary>
    public const string TraceIdHeader = "X-Trace-Id";

    private static readonly Regex TraceParentPattern = new(
        "^00-(?<traceId>[0-9a-f]{32})-[0-9a-f]{16}-[0-9a-f]{2}$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private readonly RequestDelegate _next;
    private readonly ILogger<TraceContextMiddleware> _logger;

    /// <summary>Creates the middleware.</summary>
    /// <param name="next">The next request delegate in the pipeline.</param>
    /// <param name="logger">The logger that receives the TraceId scope and the completion line.</param>
    public TraceContextMiddleware(RequestDelegate next, ILogger<TraceContextMiddleware> logger)
    {
        ArgumentNullException.ThrowIfNull(next);
        ArgumentNullException.ThrowIfNull(logger);
        _next = next;
        _logger = logger;
    }

    /// <summary>Handles one request.</summary>
    /// <param name="context">The HTTP context of the request.</param>
    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var incomingTraceId = ResolveTraceId(context.Request.Headers.TraceParent);
        if (incomingTraceId is not null)
        {
            context.TraceIdentifier = incomingTraceId;
        }

        context.Response.OnStarting(
            static state =>
            {
                var httpContext = (HttpContext)state;
                httpContext.Response.Headers[TraceIdHeader] = httpContext.TraceIdentifier;
                return Task.CompletedTask;
            },
            context);

        var startedAt = Stopwatch.GetTimestamp();
        using var scope = _logger.BeginScope(new Dictionary<string, object?> { ["TraceId"] = context.TraceIdentifier });
        await _next(context);

        // The global exception middleware runs inside this one and has already turned any unhandled
        // exception into its standardized error response, so this status code is the final one.
        LogCompletion(context, startedAt);
    }

    // Same shape as the OW calculation service's request line, so one trace ID search covers every service.
    private void LogCompletion(HttpContext context, long startedAt)
    {
        var statusCode = context.Response.StatusCode;
        var level = statusCode >= StatusCodes.Status500InternalServerError ? LogLevel.Error : LogLevel.Information;
        if (!_logger.IsEnabled(level)) return;

        _logger.Log(
            level,
            "HTTP {Method} {Path} responded {StatusCode} in {ElapsedMs} ms trace_id={TraceId}",
            context.Request.Method,
            context.Request.Path.Value,
            statusCode,
            (long)Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds,
            context.TraceIdentifier);
    }

    private static string? ResolveTraceId(string? traceParent)
    {
        var match = TraceParentPattern.Match(traceParent ?? string.Empty);
        if (!match.Success) return null;

        var traceId = match.Groups["traceId"].Value;
        return traceId.All(character => character == '0') ? null : traceId.ToLowerInvariant();
    }
}
