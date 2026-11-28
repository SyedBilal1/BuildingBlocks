namespace Shared.Foundation.Application.Interfaces.Logging;

/// <summary>
/// Application-level logging abstraction that wraps the underlying logger
/// while enriching logs with correlation/trace identifiers and optional contextual data.
/// </summary>
/// <typeparam name="T">The source type being logged.</typeparam>
public interface IApplicationLogger<T>
{
    /// <summary>
    /// Begins a logging scope with the provided state (used for correlation and context).
    /// </summary>
    /// <param name="state">Structured state values for the scope.</param>
    /// <returns>An <see cref="IDisposable"/> that ends the scope on disposal.</returns>
    IDisposable BeginScope(IReadOnlyDictionary<string, object?> state);

    void LogTrace(string message, IReadOnlyDictionary<string, object?>? state = null, params object[] args);

    void LogDebug(string message, IReadOnlyDictionary<string, object?>? state = null, params object[] args);

    void LogInformation(string message, IReadOnlyDictionary<string, object?>? state = null, params object[] args);

    void LogWarning(string message, IReadOnlyDictionary<string, object?>? state = null, params object[] args);

    void LogError(string message, IReadOnlyDictionary<string, object?>? state = null, params object[] args);

    void LogError(Exception exception, string message, IReadOnlyDictionary<string, object?>? state = null, params object[] args);

    void LogCritical(Exception exception, string message, IReadOnlyDictionary<string, object?>? state = null, params object[] args);
}
