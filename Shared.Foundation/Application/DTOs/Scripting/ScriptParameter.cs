namespace Shared.Foundation.Application.DTOs.Scripting;

/// <summary>
/// Describes a named script parameter for cataloging, documentation, or dynamic UI scenarios.
/// </summary>
public class ScriptParameter
{
    /// <summary>
    /// Gets or sets the parameter name.
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// Gets or sets the optional parameter value.
    /// </summary>
    public object? Value { get; set; }

    /// <summary>
    /// Gets or sets the optional implementation-specific parameter type.
    /// </summary>
    public string? Type { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the parameter is required.
    /// </summary>
    public bool IsRequired { get; set; }

    /// <summary>
    /// Gets or sets the optional parameter description.
    /// </summary>
    public string? Description { get; set; }
}