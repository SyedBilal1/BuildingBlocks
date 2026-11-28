namespace Shared.Foundation.Common.Middleware;

/// <summary>
/// Captures unhandled HTTP request exceptions, maps them to status codes, and emits a standardized JSON error response.
/// </summary>
public class GlobalExceptionMiddleware
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    private readonly RequestDelegate _next;
    private readonly IHostEnvironment _environment;
    private readonly GlobalExceptionHandlingOptions _options;

    public GlobalExceptionMiddleware(
        RequestDelegate next,
        IHostEnvironment environment,
        IOptions<GlobalExceptionHandlingOptions> options)
    {
        _next = next;
        _environment = environment;
        _options = options.Value;
    }

    public async Task InvokeAsync(
        HttpContext context,
        IApplicationLogger<GlobalExceptionMiddleware> logger)
    {
        try
        {
            await _next(context);
        }
        catch (Exception exception)
        {
            var (statusCode, title, errors) = MapException(exception);
            var traceId = context.TraceIdentifier ?? Activity.Current?.Id ?? Guid.NewGuid().ToString("N");

            var logState = new Dictionary<string, object?>
            {
                ["TraceId"] = traceId,
                ["StatusCode"] = statusCode,
                ["Path"] = context.Request.Path.ToString(),
                ["Method"] = context.Request.Method,
                ["ResponseStarted"] = context.Response.HasStarted
            };

            for (Exception? current = exception; current != null; current = current.InnerException)
            {
                foreach (System.Collections.DictionaryEntry entry in current.Data)
                {
                    if (entry.Key is string key && key.StartsWith("Shared.Foundation.", StringComparison.Ordinal))
                    {
                        logState.TryAdd(key, entry.Value?.ToString());
                    }
                }
            }

            logger.LogError(
                exception,
                "Unhandled exception processing {Method} {Path}",
                logState,
                context.Request.Method,
                context.Request.Path);

            if (context.Response.HasStarted)
            {
                throw;
            }

            context.Response.Clear();
            context.Response.ContentType = "application/json";
            context.Response.StatusCode = statusCode;

            var response = new ErrorResponse
            {
                TraceId = traceId,
                Status = statusCode,
                Title = title,
                Errors = errors
            };

            await context.Response.WriteAsync(JsonSerializer.Serialize(response, SerializerOptions));
        }
    }

    private (int StatusCode, string Title, IReadOnlyList<string> Errors) MapException(Exception exception)
    {
        if (exception is ValidationException validationException)
        {
            return (
                StatusCodes.Status400BadRequest,
                "Validation Failed",
                ExtractValidationErrors(validationException));
        }

        if (exception is NotFoundException notFoundException)
        {
            return (
                StatusCodes.Status404NotFound,
                "Resource Not Found",
                new[] { notFoundException.Message });
        }

        if (exception is KeyNotFoundException keyNotFoundException)
        {
            return (
                StatusCodes.Status404NotFound,
                "Resource Not Found",
                new[] { keyNotFoundException.Message });
        }

        if (exception is BusinessRuleException businessRuleException)
        {
            return (
                StatusCodes.Status409Conflict,
                "Business Rule Violation",
                new[] { businessRuleException.Message });
        }

        if (exception is DomainException domainException)
        {
            return (
                StatusCodes.Status422UnprocessableEntity,
                "Domain Error",
                new[] { domainException.Message });
        }

        if (exception is ForbiddenException forbiddenException)
        {
            return (
                StatusCodes.Status403Forbidden,
                "Forbidden",
                new[] { forbiddenException.Message });
        }

        if (exception is UnauthorizedAccessException unauthorizedException)
        {
            return (
                StatusCodes.Status401Unauthorized,
                "Unauthorized",
                new[] { unauthorizedException.Message });
        }

        if (exception is DbUpdateConcurrencyException)
        {
            return (
                StatusCodes.Status409Conflict,
                "Concurrency Conflict",
                new[] { "The record was modified by another operation. Refresh and try again." });
        }

        if (exception is DbUpdateException dbUpdateException && IsDatabaseConflict(dbUpdateException))
        {
            return (
                StatusCodes.Status409Conflict,
                "Database Conflict",
                new[] { "The requested change conflicts with existing data." });
        }

        if (TryGetSqlException(exception, out var sqlException) && IsSqlTimeout(sqlException))
        {
            return (
                StatusCodes.Status504GatewayTimeout,
                "Database Timeout",
                new[] { "The database operation timed out. Please try again." });
        }

        if (TryGetSqlException(exception, out sqlException) && IsTransientSqlException(sqlException))
        {
            return (
                StatusCodes.Status503ServiceUnavailable,
                "Database Temporarily Unavailable",
                new[] { "The database operation failed temporarily. Please try again." });
        }

        if (exception is DbUpdateException)
        {
            return (
                StatusCodes.Status500InternalServerError,
                "Database Error",
                BuildUnexpectedErrorMessage(exception));
        }

        if (exception is TimeoutException)
        {
            return (
                StatusCodes.Status504GatewayTimeout,
                "Request Timeout",
                new[] { "The operation timed out. Please try again." });
        }

        if (exception is OperationCanceledException)
        {
            return (
                499,
                "Request Cancelled",
                new[] { "The request was cancelled." });
        }

        return (
            StatusCodes.Status500InternalServerError,
            "Internal Server Error",
            BuildUnexpectedErrorMessage(exception));
    }

    private static bool IsDatabaseConflict(DbUpdateException exception)
    {
        return TryGetSqlException(exception, out var sqlException)
            && sqlException.Errors.Cast<SqlError>().Any(error => error.Number is 2601 or 2627 or 547);
    }

    private static bool IsSqlTimeout(SqlException exception)
    {
        return exception.Errors.Cast<SqlError>().Any(error => error.Number == -2);
    }

    private static bool IsTransientSqlException(SqlException exception)
    {
        return exception.Errors.Cast<SqlError>().Any(error => error.Number is 4060 or 10928 or 10929 or 40143 or 40197 or 40501 or 40613 or 49918 or 49919 or 49920 or 1205);
    }

    private static bool TryGetSqlException(Exception exception, out SqlException sqlException)
    {
        var current = exception;
        while (current != null)
        {
            if (current is SqlException found)
            {
                sqlException = found;
                return true;
            }

            current = current.InnerException;
        }

        sqlException = null!;
        return false;
    }

    private IReadOnlyList<string> ExtractValidationErrors(ValidationException exception)
    {
        if (exception.Errors != null && exception.Errors.Count > 0)
        {
            var messages = new List<string>();

            foreach (var (key, value) in exception.Errors)
            {
                if (value == null)
                {
                    continue;
                }

                foreach (var message in value)
                {
                    messages.Add(string.IsNullOrWhiteSpace(key)
                        ? message
                        : $"{key}: {message}");
                }
            }

            if (messages.Count > 0)
            {
                return messages;
            }
        }

        return new[] { exception.Message };
    }

    private IReadOnlyList<string> BuildUnexpectedErrorMessage(Exception exception)
    {
        // Do not leak internal details or stack traces unless detailed errors are explicitly enabled
        // (via configuration) or the app is running in the Development environment.
        if (_options.DetailedErrors || _environment.IsDevelopment())
        {
            return new[] { exception.Message };
        }

        return new[] { "An unexpected error occurred." };
    }

    private sealed class ErrorResponse
    {
        public string TraceId { get; init; } = string.Empty;

        public int Status { get; init; }

        public string Title { get; init; } = string.Empty;

        public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();
    }
}
