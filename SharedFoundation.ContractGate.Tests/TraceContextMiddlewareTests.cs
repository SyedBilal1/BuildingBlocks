using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Shared.Foundation.Common.Middleware;
using Shared.Foundation.Extensions;

namespace SharedFoundation.ContractGate.Tests;

/// <summary>
/// Every request must leave one log line that carries its trace ID, so a failing request seen in the
/// browser (X-Trace-Id header or traceId in the error body) can be joined to the service log.
/// </summary>
public class TraceContextMiddlewareTests
{
    private const string TraceId = "8f959a14d5a523c3d038312ddb1b7a9b";

    [Test]
    public async Task Request_LogsCompletionLineWithTraceId()
    {
        var logger = new RecordingLogger();
        var middleware = new TraceContextMiddleware(
            context =>
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return Task.CompletedTask;
            },
            logger);

        await middleware.InvokeAsync(NewContext());

        var entry = logger.Entries.Single();
        await Assert.That(entry.Level).IsEqualTo(LogLevel.Information);
        await Assert.That(entry.Message).StartsWith("HTTP GET /api/items/1 responded 404 in ");
        await Assert.That(entry.Message).EndsWith($" ms trace_id={TraceId}");
    }

    [Test]
    public async Task LogsWrittenDuringRequest_CarryTraceIdScope()
    {
        var logger = new RecordingLogger();
        IReadOnlyDictionary<string, object?>? scopeDuringRequest = null;
        var middleware = new TraceContextMiddleware(
            _ =>
            {
                scopeDuringRequest = logger.CurrentScope;
                return Task.CompletedTask;
            },
            logger);

        await middleware.InvokeAsync(NewContext());

        await Assert.That(scopeDuringRequest).IsNotNull();
        await Assert.That(scopeDuringRequest!["TraceId"]).IsEqualTo(TraceId);
    }

    [Test]
    public async Task ServerError_IsLoggedAsError()
    {
        var logger = new RecordingLogger();
        var middleware = new TraceContextMiddleware(
            context =>
            {
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                return Task.CompletedTask;
            },
            logger);

        await middleware.InvokeAsync(NewContext());

        await Assert.That(logger.Entries.Single().Level).IsEqualTo(LogLevel.Error);
    }

    [Test]
    public async Task UnhandledException_IsHandledByGlobalExceptionMiddlewareAndLoggedAsServerError()
    {
        var logger = new RecordingLogger();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IHostEnvironment>(new ProductionHostEnvironment());
        services.AddSharedFoundationExceptionHandling(new ConfigurationBuilder().Build());
        services.AddSingleton<ILogger<TraceContextMiddleware>>(logger);
        await using var provider = services.BuildServiceProvider();

        // The documented pipeline order: the trace middleware wraps the global exception middleware,
        // which turns the exception into the standardized 500 response.
        var app = new ApplicationBuilder(provider);
        app.UseSharedFoundationTraceContext();
        app.UseSharedFoundationExceptionHandling();
        app.Run(_ => throw new InvalidOperationException("boom"));
        var pipeline = app.Build();

        await using var scope = provider.CreateAsyncScope();
        var context = NewContext();
        context.RequestServices = scope.ServiceProvider;
        await pipeline(context);

        await Assert.That(context.Response.StatusCode).IsEqualTo(StatusCodes.Status500InternalServerError);
        var entry = logger.Entries.Single();
        await Assert.That(entry.Level).IsEqualTo(LogLevel.Error);
        await Assert.That(entry.Message).Contains("responded 500 in ");
        await Assert.That(entry.Message).EndsWith($"trace_id={TraceId}");
    }

    [Test]
    [Arguments("00-8f959a14d5a523c3d038312ddb1b7a9b-00f067aa0ba902b7-01")]
    [Arguments("00-8F959A14D5A523C3D038312DDB1B7A9B-00F067AA0BA902B7-01")]
    public async Task ValidTraceparent_BecomesTheTraceIdOfTheRequestAndTheResponseHeader(string traceParent)
    {
        var (traceIdSeenByTheApp, response) = await SendThroughRealServer(traceParent);

        await Assert.That(traceIdSeenByTheApp).IsEqualTo(TraceId);
        await Assert.That(response.Headers.GetValues(TraceContextMiddleware.TraceIdHeader).Single()).IsEqualTo(TraceId);
    }

    [Test]
    [Arguments(null)]
    [Arguments("not-a-traceparent")]
    [Arguments("01-8f959a14d5a523c3d038312ddb1b7a9b-00f067aa0ba902b7-01")]
    [Arguments("00-00000000000000000000000000000000-00f067aa0ba902b7-01")]
    [Arguments("00-8f959a14d5a523c3d038312ddb1b7a9b-00f067aa0ba902b7-01-extra")]
    public async Task MissingOrInvalidTraceparent_KeepsTheServerTraceIdentifier(string? traceParent)
    {
        var (traceIdSeenByTheApp, response) = await SendThroughRealServer(traceParent);

        await Assert.That(traceIdSeenByTheApp).IsNotNull();
        await Assert.That(traceIdSeenByTheApp).IsNotEqualTo(TraceId);
        await Assert.That(traceIdSeenByTheApp).IsNotEqualTo(new string('0', 32));
        await Assert.That(response.Headers.GetValues(TraceContextMiddleware.TraceIdHeader).Single()).IsEqualTo(traceIdSeenByTheApp!);
    }

    // A real ASP.NET Core server (in memory), so the X-Trace-Id header is written by the same
    // response-start callback a service relies on.
    private static async Task<(string? TraceIdSeenByTheApp, HttpResponseMessage Response)> SendThroughRealServer(string? traceParent)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        await using var app = builder.Build();
        string? traceIdSeenByTheApp = null;
        app.UseSharedFoundationTraceContext();
        app.Run(context =>
        {
            traceIdSeenByTheApp = context.TraceIdentifier;
            return context.Response.WriteAsync("ok");
        });
        await app.StartAsync();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/items/1");
        if (traceParent is not null) request.Headers.TryAddWithoutValidation("traceparent", traceParent);
        var response = await app.GetTestClient().SendAsync(request);
        await app.StopAsync();
        return (traceIdSeenByTheApp, response);
    }

    private sealed class ProductionHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Production;
        public string ApplicationName { get; set; } = "TraceContextMiddlewareTests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private static DefaultHttpContext NewContext()
    {
        var context = new DefaultHttpContext();
        context.Request.Method = HttpMethods.Get;
        context.Request.Path = "/api/items/1";
        context.Request.Headers.TraceParent = $"00-{TraceId}-00f067aa0ba902b7-01";
        return context;
    }

    private sealed class RecordingLogger : ILogger<TraceContextMiddleware>
    {
        private readonly Stack<IReadOnlyDictionary<string, object?>> _scopes = new();

        public List<(LogLevel Level, string Message)> Entries { get; } = [];

        public IReadOnlyDictionary<string, object?>? CurrentScope => _scopes.Count > 0 ? _scopes.Peek() : null;

        public IDisposable BeginScope<TState>(TState state) where TState : notnull
        {
            var values = state as IEnumerable<KeyValuePair<string, object?>> ?? [];
            _scopes.Push(values.ToDictionary(pair => pair.Key, pair => pair.Value));
            return new ScopeHandle(_scopes);
        }

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            => Entries.Add((logLevel, formatter(state, exception)));

        private sealed class ScopeHandle(Stack<IReadOnlyDictionary<string, object?>> scopes) : IDisposable
        {
            public void Dispose() => scopes.Pop();
        }
    }
}
