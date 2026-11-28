using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Shared.Foundation.Application.Interfaces.Logging;
using Shared.Foundation.Application.Behaviors;
using Shared.Foundation.Common.Middleware;
using DomainException = Shared.Foundation.Common.Exceptions.DomainException;
using NotFoundException = Shared.Foundation.Common.Exceptions.NotFoundException;
using BusinessRuleException = Shared.Foundation.Common.Exceptions.BusinessRuleException;
using ValidationException = Shared.Foundation.Common.Exceptions.ValidationException;

namespace Shared.Foundation.Tests;

public class GlobalExceptionMiddlewareTests
{
    private sealed class SampleDomainException : DomainException
    {
        public SampleDomainException(string message) : base(message) { }
    }

    private static async Task<(int Status, string Title, string[] Errors)> InvokeAsync(
        Exception thrown,
        bool detailedErrors,
        string environmentName)
    {
        var environment = new TestHostEnvironment { EnvironmentName = environmentName };
        var options = Options.Create(new GlobalExceptionHandlingOptions { DetailedErrors = detailedErrors });
        RequestDelegate next = _ => throw thrown;
        var middleware = new GlobalExceptionMiddleware(next, environment, options);

        var context = new DefaultHttpContext();
        context.Request.Path = "/test";
        context.Request.Method = "GET";
        using var body = new MemoryStream();
        context.Response.Body = body;

        await middleware.InvokeAsync(context, new NoOpApplicationLogger<GlobalExceptionMiddleware>());

        body.Position = 0;
        using var document = JsonDocument.Parse(body);
        var root = document.RootElement;
        var status = root.GetProperty("status").GetInt32();
        var title = root.GetProperty("title").GetString() ?? string.Empty;
        var errors = root.GetProperty("errors").EnumerateArray().Select(e => e.GetString() ?? string.Empty).ToArray();

        return (status, title, errors);
    }

    [Test]
    public async Task ValidationException_ReturnsBadRequestWithFieldErrors()
    {
        var exception = new ValidationException("Email", "Email is required");

        var (status, title, errors) = await InvokeAsync(exception, detailedErrors: false, environmentName: "prod");

        await Assert.That(status).IsEqualTo(StatusCodes.Status400BadRequest);
        await Assert.That(title).IsEqualTo("Validation Failed");
        await Assert.That(errors).Contains("Email: Email is required");
    }

    [Test]
    public async Task BusinessRuleException_ReturnsConflictWithMessage()
    {
        var exception = new BusinessRuleException("Policy period already priced.");

        var (status, title, errors) = await InvokeAsync(exception, detailedErrors: false, environmentName: "prod");

        await Assert.That(status).IsEqualTo(StatusCodes.Status409Conflict);
        await Assert.That(title).IsEqualTo("Business Rule Violation");
        await Assert.That(errors).Contains("Policy period already priced.");
    }

    [Test]
    public async Task DomainException_ReturnsUnprocessableEntityWithMessage()
    {
        var exception = new SampleDomainException("Triangle is not balanced.");

        var (status, title, errors) = await InvokeAsync(exception, detailedErrors: false, environmentName: "prod");

        await Assert.That(status).IsEqualTo(StatusCodes.Status422UnprocessableEntity);
        await Assert.That(title).IsEqualTo("Domain Error");
        await Assert.That(errors).Contains("Triangle is not balanced.");
    }

    [Test]
    public async Task NotFoundException_ReturnsNotFoundWithMessage()
    {
        var exception = new NotFoundException("Submission", 42);

        var (status, title, errors) = await InvokeAsync(exception, detailedErrors: false, environmentName: "prod");

        await Assert.That(status).IsEqualTo(StatusCodes.Status404NotFound);
        await Assert.That(title).IsEqualTo("Resource Not Found");
        await Assert.That(errors).Contains("Entity 'Submission' with key '42' was not found.");
    }

    [Test]
    public async Task DbUpdateConcurrencyException_ReturnsConflictWithHumanReadableMessage()
    {
        var exception = new DbUpdateConcurrencyException("Optimistic concurrency failed.");

        var (status, title, errors) = await InvokeAsync(exception, detailedErrors: false, environmentName: "prod");

        await Assert.That(status).IsEqualTo(StatusCodes.Status409Conflict);
        await Assert.That(title).IsEqualTo("Concurrency Conflict");
        await Assert.That(errors).Contains("The record was modified by another operation. Refresh and try again.");
    }

    [Test]
    public async Task DbUpdateException_ReturnsDatabaseErrorWithoutLeakingDetails()
    {
        var exception = new DbUpdateException("Sensitive database write detail");

        var (status, title, errors) = await InvokeAsync(exception, detailedErrors: false, environmentName: "prod");

        await Assert.That(status).IsEqualTo(StatusCodes.Status500InternalServerError);
        await Assert.That(title).IsEqualTo("Database Error");
        await Assert.That(errors).Contains("An unexpected error occurred.");
        await Assert.That(errors.Contains("Sensitive database write detail")).IsFalse();
    }

    [Test]
    public async Task TimeoutException_ReturnsGatewayTimeoutWithHumanReadableMessage()
    {
        var exception = new TimeoutException("Sensitive timeout detail");

        var (status, title, errors) = await InvokeAsync(exception, detailedErrors: false, environmentName: "prod");

        await Assert.That(status).IsEqualTo(StatusCodes.Status504GatewayTimeout);
        await Assert.That(title).IsEqualTo("Request Timeout");
        await Assert.That(errors).Contains("The operation timed out. Please try again.");
    }

    [Test]
    public async Task OperationCanceledException_ReturnsClientClosedRequest()
    {
        var exception = new OperationCanceledException("Request token cancelled.");

        var (status, title, errors) = await InvokeAsync(exception, detailedErrors: false, environmentName: "prod");

        await Assert.That(status).IsEqualTo(499);
        await Assert.That(title).IsEqualTo("Request Cancelled");
        await Assert.That(errors).Contains("The request was cancelled.");
    }

    [Test]
    public async Task UnexpectedException_WithDetailedErrorsDisabled_ReturnsGenericMessage()
    {
        var exception = new InvalidOperationException("Sensitive database failure detail");

        var (status, title, errors) = await InvokeAsync(exception, detailedErrors: false, environmentName: "prod");

        await Assert.That(status).IsEqualTo(StatusCodes.Status500InternalServerError);
        await Assert.That(title).IsEqualTo("Internal Server Error");
        await Assert.That(errors).Contains("An unexpected error occurred.");
        await Assert.That(errors.Contains("Sensitive database failure detail")).IsFalse();
    }

    [Test]
    public async Task UnexpectedException_WithDetailedErrorsEnabled_ReturnsRealMessage()
    {
        var exception = new InvalidOperationException("Root cause detail");

        var (status, title, errors) = await InvokeAsync(exception, detailedErrors: true, environmentName: "prod");

        await Assert.That(status).IsEqualTo(StatusCodes.Status500InternalServerError);
        await Assert.That(title).IsEqualTo("Internal Server Error");
        await Assert.That(errors).Contains("Root cause detail");
    }

    [Test]
    public async Task UnexpectedException_InDevelopmentEnvironment_ReturnsRealMessageEvenWhenFlagDisabled()
    {
        var exception = new InvalidOperationException("Local dev detail");

        var (status, _, errors) = await InvokeAsync(exception, detailedErrors: false, environmentName: "Development");

        await Assert.That(status).IsEqualTo(StatusCodes.Status500InternalServerError);
        await Assert.That(errors).Contains("Local dev detail");
    }

    [Test]
    public async Task StartedResponse_LogsAndRethrowsOriginalExceptionWithoutChangingBody()
    {
        var exception = new InvalidOperationException("stream failure");
        var context = new DefaultHttpContext();
        context.Features.Set<IHttpResponseFeature>(new StartedResponseFeature());
        using var body = new MemoryStream();
        context.Response.Body = body;
        await context.Response.WriteAsync("partial");
        var logger = new NoOpApplicationLogger<GlobalExceptionMiddleware>();
        var middleware = CreateMiddleware(_ => throw exception);
        Exception? thrown = null;

        try
        {
            await middleware.InvokeAsync(context, logger);
        }
        catch (Exception caught)
        {
            thrown = caught;
        }

        await Assert.That(ReferenceEquals(thrown, exception)).IsTrue();
        await Assert.That(logger.ErrorCount).IsEqualTo(1);
        await Assert.That(ReferenceEquals(logger.LoggedException, exception)).IsTrue();
        await Assert.That(System.Text.Encoding.UTF8.GetString(body.ToArray())).IsEqualTo("partial");
    }

    [Test]
    public async Task UnstartedResponse_ClearsPartialBodyAndLogsCleanupDetailsWithoutExposingThem()
    {
        var operationException = new InvalidOperationException("private operation failure");
        var cleanupException = new InvalidOperationException("private rollback failure");
        operationException.Data["Shared.Foundation.RollbackFailure"] = cleanupException;
        var exception = new InvalidOperationException("private contextual failure", operationException);
        var logger = new NoOpApplicationLogger<GlobalExceptionMiddleware>();
        var context = new DefaultHttpContext { TraceIdentifier = "trace-test" };
        context.Request.Path = "/test";
        context.Request.Method = "POST";
        using var body = new MemoryStream();
        context.Response.Body = body;
        context.Response.ContentLength = 7;
        var middleware = CreateMiddleware(async httpContext =>
        {
            await httpContext.Response.WriteAsync("partial");
            throw exception;
        });

        await middleware.InvokeAsync(context, logger);

        body.Position = 0;
        using var document = JsonDocument.Parse(body);
        await Assert.That(document.RootElement.GetProperty("traceId").GetString()).IsEqualTo("trace-test");
        await Assert.That(document.RootElement.GetProperty("status").GetInt32()).IsEqualTo(500);
        await Assert.That(context.Response.ContentLength).IsNull();
        await Assert.That(logger.ErrorCount).IsEqualTo(1);
        await Assert.That(logger.LoggedState!["Shared.Foundation.RollbackFailure"]?.ToString()).IsEqualTo(cleanupException.ToString());
        await Assert.That(document.RootElement.GetRawText().Contains("private", StringComparison.Ordinal)).IsFalse();
    }

    [Test]
    public async Task LoggingBehavior_PropagatesSameExceptionAndOnlyGlobalBoundaryLogsIt()
    {
        var exception = new InvalidOperationException("handler failure");
        var requestLogger = new NoOpApplicationLogger<LoggingBehavior<SampleRequest, int>>();
        var behavior = new LoggingBehavior<SampleRequest, int>(requestLogger);
        var globalLogger = new NoOpApplicationLogger<GlobalExceptionMiddleware>();
        async Task InvokeHandlerAsync(HttpContext context)
        {
            await behavior.Handle(new SampleRequest(), _ => ThrowHandlerException(exception), CancellationToken.None);
        }
        var middleware = CreateMiddleware(InvokeHandlerAsync);
        var context = new DefaultHttpContext();
        using var body = new MemoryStream();
        context.Response.Body = body;

        await middleware.InvokeAsync(context, globalLogger);

        await Assert.That(requestLogger.ErrorCount).IsEqualTo(0);
        await Assert.That((bool)requestLogger.LoggedState!["Succeeded"]!).IsFalse();
        await Assert.That(requestLogger.LoggedState.ContainsKey("ElapsedMilliseconds")).IsTrue();
        await Assert.That(globalLogger.ErrorCount).IsEqualTo(1);
        await Assert.That(ReferenceEquals(globalLogger.LoggedException, exception)).IsTrue();
        await Assert.That(exception.StackTrace).Contains(nameof(ThrowHandlerException));
    }

    private static Task<int> ThrowHandlerException(Exception exception) => throw exception;

    private static GlobalExceptionMiddleware CreateMiddleware(RequestDelegate next) =>
        new(next, new TestHostEnvironment(), Options.Create(new GlobalExceptionHandlingOptions()));

    private sealed record SampleRequest;

    private sealed class StartedResponseFeature : HttpResponseFeature
    {
        public override bool HasStarted => true;
    }

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string ApplicationName { get; set; } = "Tests";
        public string EnvironmentName { get; set; } = "Production";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class NoOpApplicationLogger<T> : IApplicationLogger<T>
    {
        public int ErrorCount { get; private set; }
        public Exception? LoggedException { get; private set; }
        public IReadOnlyDictionary<string, object?>? LoggedState { get; private set; }

        public IDisposable BeginScope(IReadOnlyDictionary<string, object?> state) => new NoOpScope();

        public void LogTrace(string message, IReadOnlyDictionary<string, object?>? state = null, params object[] args) { }

        public void LogDebug(string message, IReadOnlyDictionary<string, object?>? state = null, params object[] args) { }

        public void LogInformation(string message, IReadOnlyDictionary<string, object?>? state = null, params object[] args) => LoggedState = state;

        public void LogWarning(string message, IReadOnlyDictionary<string, object?>? state = null, params object[] args) { }

        public void LogError(string message, IReadOnlyDictionary<string, object?>? state = null, params object[] args) { }

        public void LogError(Exception exception, string message, IReadOnlyDictionary<string, object?>? state = null, params object[] args)
        {
            ErrorCount++;
            LoggedException = exception;
            LoggedState = state;
        }

        public void LogCritical(Exception exception, string message, IReadOnlyDictionary<string, object?>? state = null, params object[] args) { }

        private sealed class NoOpScope : IDisposable
        {
            public void Dispose() { }
        }
    }
}
