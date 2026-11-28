namespace Shared.Foundation.Application.Interfaces.Scripting;

/// <summary>
/// Provides optional discovery for known script definitions.
/// </summary>
public interface IScriptCatalog
{
    /// <summary>
    /// Checks whether a script is registered in the catalog.
    /// </summary>
    /// <param name="scriptName">The script name.</param>
    /// <returns>True when the script is registered; otherwise, false.</returns>
    bool Exists(string scriptName);

    /// <summary>
    /// Gets a registered script definition by name.
    /// </summary>
    /// <param name="scriptName">The script name.</param>
    /// <returns>The script definition when found; otherwise, null.</returns>
    ScriptDefinition? GetScript(string scriptName);

    /// <summary>
    /// Gets all registered script definitions.
    /// </summary>
    /// <returns>All registered script definitions.</returns>
    IReadOnlyCollection<ScriptDefinition> GetAll();
}