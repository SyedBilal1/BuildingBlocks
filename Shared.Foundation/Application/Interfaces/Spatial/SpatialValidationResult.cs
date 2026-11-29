namespace Shared.Foundation.Application.Interfaces.Spatial;

/// <summary>
/// Outcome of validating a geometry for spatial operations.
/// </summary>
public sealed record SpatialValidationResult(IReadOnlyList<string> Errors)
{
    public static SpatialValidationResult Valid { get; } = new([]);

    public bool IsValid => Errors.Count == 0;
}
