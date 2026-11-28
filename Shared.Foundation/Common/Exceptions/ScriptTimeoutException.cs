namespace Shared.Foundation.Common.Exceptions;

/// <summary>
/// Exception thrown when a script exceeds its configured timeout.
/// </summary>
public class ScriptTimeoutException : ScriptExecutionException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ScriptTimeoutException" /> class.
    /// </summary>
    /// <param name="scriptName">The script name.</param>
    /// <param name="timeout">The configured timeout.</param>
    public ScriptTimeoutException(string scriptName, TimeSpan timeout)
        : base(scriptName, $"Script '{scriptName}' exceeded the configured timeout of {timeout}.")
    {
        Timeout = timeout;
    }

    /// <summary>
    /// Gets the timeout that was exceeded.
    /// </summary>
    public TimeSpan Timeout { get; }
}