namespace Shared.Foundation.Common.Exceptions;

/// <summary>
/// Exception thrown when a script is not registered or cannot be found.
/// </summary>
public class ScriptNotFoundException : ScriptExecutionException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ScriptNotFoundException" /> class.
    /// </summary>
    /// <param name="scriptName">The script name.</param>
    public ScriptNotFoundException(string scriptName)
        : base(scriptName, $"Script '{scriptName}' was not found.")
    {
    }
}