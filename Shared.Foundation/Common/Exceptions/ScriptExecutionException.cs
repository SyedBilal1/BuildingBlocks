namespace Shared.Foundation.Common.Exceptions;

/// <summary>
/// Base exception for script execution failures.
/// </summary>
public class ScriptExecutionException : DomainException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ScriptExecutionException" /> class.
    /// </summary>
    /// <param name="message">The exception message.</param>
    public ScriptExecutionException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ScriptExecutionException" /> class.
    /// </summary>
    /// <param name="message">The exception message.</param>
    /// <param name="innerException">The inner exception.</param>
    public ScriptExecutionException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ScriptExecutionException" /> class for a script.
    /// </summary>
    /// <param name="scriptName">The script name.</param>
    /// <param name="message">The failure message.</param>
    public ScriptExecutionException(string scriptName, string message)
        : base(message)
    {
        ScriptName = scriptName;
    }

    /// <summary>
    /// Gets the script name associated with the failure, when available.
    /// </summary>
    public string? ScriptName { get; }
}