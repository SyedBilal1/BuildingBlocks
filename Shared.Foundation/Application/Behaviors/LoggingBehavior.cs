namespace Shared.Foundation.Application.Behaviors;

/// <summary>
/// Pipeline behavior that logs the execution of requests and responses.
/// Captures request names and execution time without duplicating global exception logging.
/// </summary>
/// <typeparam name="TRequest">The type of the request.</typeparam>
/// <typeparam name="TResponse">The type of the response.</typeparam>
/// <remarks>
/// This behavior provides comprehensive logging for debugging and monitoring purposes.
/// Exceptions propagate to the host's exception boundary.
/// </remarks>
/// <example>
/// <code>
/// // Automatic logging output for any request:
/// [12:34:56 INF] Handling GetUserByIdQuery
/// [12:34:56 INF] Finished GetUserByIdQuery in 45ms (Succeeded: True)
/// </code>
/// </example>
public class LoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IApplicationLogger<LoggingBehavior<TRequest, TResponse>> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="LoggingBehavior{TRequest, TResponse}"/> class.
    /// </summary>
    /// <param name="logger">The logger instance.</param>
    public LoggingBehavior(IApplicationLogger<LoggingBehavior<TRequest, TResponse>> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Handles the request by logging execution details.
    /// </summary>
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;
        var stopwatch = Stopwatch.StartNew();
        var succeeded = false;

        _logger.LogInformation(
            "Handling {RequestName}",
            state: new Dictionary<string, object?>
            {
                ["RequestName"] = requestName
            },
            requestName);
        try
        {
            var response = await next();
            succeeded = true;
            return response;
        }
        finally
        {
            stopwatch.Stop();

            _logger.LogInformation(
                "Finished {RequestName} in {ElapsedMilliseconds}ms (Succeeded: {Succeeded})",
                state: new Dictionary<string, object?>
                {
                    ["RequestName"] = requestName,
                    ["ElapsedMilliseconds"] = stopwatch.ElapsedMilliseconds,
                    ["Succeeded"] = succeeded
                },
                requestName,
                stopwatch.ElapsedMilliseconds,
                succeeded);
        }
    }
}
