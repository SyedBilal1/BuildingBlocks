namespace Shared.Foundation.Infrastructure.Scripting;

/// <summary>
/// Thread-safe in-memory implementation of IScriptCatalog.
/// </summary>
public class InMemoryScriptCatalog : IScriptCatalog
{
    private readonly ConcurrentDictionary<string, ScriptDefinition> _scripts;

    /// <summary>
    /// Initializes a new instance of the <see cref="InMemoryScriptCatalog" /> class.
    /// </summary>
    public InMemoryScriptCatalog()
    {
        _scripts = new ConcurrentDictionary<string, ScriptDefinition>(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="InMemoryScriptCatalog" /> class with script definitions.
    /// </summary>
    /// <param name="scripts">The scripts to register.</param>
    public InMemoryScriptCatalog(IEnumerable<ScriptDefinition> scripts)
        : this()
    {
        ArgumentNullException.ThrowIfNull(scripts);

        foreach (var script in scripts)
        {
            RegisterScript(script);
        }
    }

    /// <summary>
    /// Registers or replaces a script definition.
    /// </summary>
    /// <param name="script">The script definition.</param>
    public void RegisterScript(ScriptDefinition script)
    {
        ArgumentNullException.ThrowIfNull(script);
        ArgumentException.ThrowIfNullOrWhiteSpace(script.Name, nameof(script.Name));

        _scripts[script.Name] = script;
    }

    /// <inheritdoc />
    public bool Exists(string scriptName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(scriptName, nameof(scriptName));

        return _scripts.ContainsKey(scriptName);
    }

    /// <inheritdoc />
    public ScriptDefinition? GetScript(string scriptName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(scriptName, nameof(scriptName));

        return _scripts.TryGetValue(scriptName, out var script) ? script : null;
    }

    /// <inheritdoc />
    public IReadOnlyCollection<ScriptDefinition> GetAll()
    {
        return _scripts.Values.OrderBy(script => script.Name).ToList();
    }
}