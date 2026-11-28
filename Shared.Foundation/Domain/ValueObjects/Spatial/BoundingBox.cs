using System.Globalization;
using Shared.Foundation.Common.Constants;

namespace Shared.Foundation.Domain.ValueObjects.Spatial;

/// <summary>
/// Immutable WGS 84 latitude/longitude rectangle. Boxes that cross the antimeridian are not supported.
/// </summary>
public sealed class BoundingBox : ValueObject
{
    /// <exception cref="ValidationException">A bound is invalid or a minimum exceeds its maximum.</exception>
    public BoundingBox(double minLatitude, double minLongitude, double maxLatitude, double maxLongitude)
    {
        GeoPoint.EnsureLatitude(minLatitude, nameof(minLatitude));
        GeoPoint.EnsureLongitude(minLongitude, nameof(minLongitude));
        GeoPoint.EnsureLatitude(maxLatitude, nameof(maxLatitude));
        GeoPoint.EnsureLongitude(maxLongitude, nameof(maxLongitude));

        if (minLatitude > maxLatitude)
        {
            throw new ValidationException(nameof(minLatitude), "Minimum latitude cannot exceed maximum latitude.");
        }

        if (minLongitude > maxLongitude)
        {
            throw new ValidationException(
                nameof(minLongitude),
                "Minimum longitude cannot exceed maximum longitude; boxes crossing the antimeridian are not supported.");
        }

        MinLatitude = minLatitude;
        MinLongitude = minLongitude;
        MaxLatitude = maxLatitude;
        MaxLongitude = maxLongitude;
    }

    public double MinLatitude { get; }

    public double MinLongitude { get; }

    public double MaxLatitude { get; }

    public double MaxLongitude { get; }

    public GeoPoint SouthWest => new(MinLatitude, MinLongitude);

    public GeoPoint NorthEast => new(MaxLatitude, MaxLongitude);

    /// <summary>
    /// Returns <see langword="true"/> when the position lies inside or on the edge of the box.
    /// </summary>
    public bool Contains(GeoPoint point)
    {
        ArgumentNullException.ThrowIfNull(point);
        return point.Latitude >= MinLatitude && point.Latitude <= MaxLatitude
            && point.Longitude >= MinLongitude && point.Longitude <= MaxLongitude;
    }

    /// <summary>
    /// Returns <see langword="true"/> when the boxes share at least one position, including touching edges.
    /// </summary>
    public bool Intersects(BoundingBox other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return MinLatitude <= other.MaxLatitude && MaxLatitude >= other.MinLatitude
            && MinLongitude <= other.MaxLongitude && MaxLongitude >= other.MinLongitude;
    }

    /// <summary>
    /// Smallest box that encloses every position within <paramref name="radiusMeters"/> of <paramref name="center"/>.
    /// Near a pole or the antimeridian the longitude range widens to the full -180..180 span, so the box
    /// is a safe index prefilter that should be refined with an exact distance check.
    /// </summary>
    /// <exception cref="ValidationException">The radius is negative, NaN, or infinite.</exception>
    public static BoundingBox FromRadius(GeoPoint center, double radiusMeters)
    {
        ArgumentNullException.ThrowIfNull(center);
        if (!double.IsFinite(radiusMeters) || radiusMeters < 0)
        {
            throw new ValidationException(nameof(radiusMeters), "Radius must be a finite, non-negative number of meters.");
        }

        var angularDegrees = GeodesicMath.AngularDistanceDegrees(radiusMeters);
        var minLatitude = center.Latitude - angularDegrees;
        var maxLatitude = center.Latitude + angularDegrees;

        if (minLatitude <= FoundationConstants.Spatial.MinLatitude || maxLatitude >= FoundationConstants.Spatial.MaxLatitude)
        {
            return new BoundingBox(
                Math.Max(minLatitude, FoundationConstants.Spatial.MinLatitude),
                FoundationConstants.Spatial.MinLongitude,
                Math.Min(maxLatitude, FoundationConstants.Spatial.MaxLatitude),
                FoundationConstants.Spatial.MaxLongitude);
        }

        var longitudeDelta = GeodesicMath.ToDegrees(Math.Asin(
            Math.Sin(GeodesicMath.ToRadians(angularDegrees)) / Math.Cos(GeodesicMath.ToRadians(center.Latitude))));
        var minLongitude = center.Longitude - longitudeDelta;
        var maxLongitude = center.Longitude + longitudeDelta;

        if (minLongitude < FoundationConstants.Spatial.MinLongitude || maxLongitude > FoundationConstants.Spatial.MaxLongitude)
        {
            minLongitude = FoundationConstants.Spatial.MinLongitude;
            maxLongitude = FoundationConstants.Spatial.MaxLongitude;
        }

        return new BoundingBox(minLatitude, minLongitude, maxLatitude, maxLongitude);
    }

    public override string ToString() =>
        string.Create(CultureInfo.InvariantCulture, $"[{MinLatitude}, {MinLongitude}, {MaxLatitude}, {MaxLongitude}]");

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return MinLatitude;
        yield return MinLongitude;
        yield return MaxLatitude;
        yield return MaxLongitude;
    }
}
