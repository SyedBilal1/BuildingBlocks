namespace Shared.Foundation.Domain.ValueObjects.Spatial;

/// <summary>
/// Immutable WGS 84 polygon described by an exterior ring and optional holes.
/// Rings are closed automatically; topology (for example self-intersection) is validated by <c>ISpatialService</c>.
/// </summary>
public sealed class GeoPolygon : ValueObject
{
    /// <exception cref="ValidationException">A ring has fewer than three distinct positions or contains null positions.</exception>
    public GeoPolygon(IEnumerable<GeoPoint> exteriorRing, IEnumerable<IEnumerable<GeoPoint>>? holes = null)
    {
        ExteriorRing = NormalizeRing(exteriorRing, nameof(exteriorRing));
        Holes = holes is null
            ? []
            : [.. holes.Select((hole, index) => NormalizeRing(hole, $"{nameof(holes)}[{index}]"))];
    }

    /// <summary>
    /// Closed exterior ring; the first and last positions are equal.
    /// </summary>
    public IReadOnlyList<GeoPoint> ExteriorRing { get; }

    /// <summary>
    /// Closed interior rings.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<GeoPoint>> Holes { get; }

    private static IReadOnlyList<GeoPoint> NormalizeRing(IEnumerable<GeoPoint> ring, string propertyName)
    {
        if (ring is null)
        {
            throw new ValidationException(propertyName, "A polygon ring is required.");
        }

        List<GeoPoint> positions = [.. ring];
        if (positions.Any(position => position is null))
        {
            throw new ValidationException(propertyName, "A polygon ring cannot contain null positions.");
        }

        if (positions.Distinct().Count() < 3)
        {
            throw new ValidationException(propertyName, "A polygon ring needs at least three distinct positions.");
        }

        if (positions[0] != positions[^1])
        {
            positions.Add(positions[0]);
        }

        return positions.AsReadOnly();
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return ExteriorRing.Count;
        foreach (var position in ExteriorRing)
        {
            yield return position;
        }

        foreach (var hole in Holes)
        {
            yield return hole.Count;
            foreach (var position in hole)
            {
                yield return position;
            }
        }
    }
}
