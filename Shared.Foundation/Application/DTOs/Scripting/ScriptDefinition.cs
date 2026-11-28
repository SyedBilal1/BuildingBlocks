namespace Shared.Foundation.Application.DTOs.Scripting;

/// <summary>
/// Describes a script known to a script catalog.
/// </summary>
public class ScriptDefinition
{
    /// <summary>
    /// Gets or sets the unique script name.
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// Gets or sets the script description.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the implementation-specific script engine name.
    /// </summary>
    public string Engine { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether the script is enabled.
    /// </summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>
    /// Gets or sets the optional default timeout for this script.
    /// </summary>
    public TimeSpan? DefaultTimeout { get; set; }

    /// <summary>
    /// Gets or sets optional catalog metadata.
    /// </summary>
    public IReadOnlyDictionary<string, string>? Metadata { get; set; }
}