using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Shared.Foundation.Common.Constants;

namespace Shared.Foundation.Domain.ValueObjects.Spatial;

/// <summary>
/// Immutable WGS 84 (SRID 4326) geographic position expressed in decimal degrees.
/// </summary>
public sealed class GeoPoint : ValueObject
{
    /// <summary>
    /// Creates a position after validating that both coordinates are finite and within WGS 84 bounds.
    /// </summary>
    /// <exception cref="ValidationException">A coordinate is NaN, infinite, or out of range.</exception>
    public GeoPoint(double latitude, double longitude)
    {
        EnsureLatitude(latitude, nameof(latitude));
        EnsureLongitude(longitude, nameof(longitude));
        Latitude = latitude;
        Longitude = longitude;
    }

    public double Latitude { get; }

    public double Longitude { get; }

    /// <summary>
    /// Always <see cref="FoundationConstants.Spatial.Wgs84Srid"/>; latitude/longitude values are only meaningful in WGS 84.
    /// </summary>
    public int Srid => FoundationConstants.Spatial.Wgs84Srid;

    public static bool TryCreate(double latitude, double longitude, [NotNullWhen(true)] out GeoPoint? point)
    {
        point = IsValidLatitude(latitude) && IsValidLongitude(longitude) ? new GeoPoint(latitude, longitude) : null;
        return point is not null;
    }

    public static bool IsValidLatitude(double latitude) =>
        double.IsFinite(latitude)
        && latitude >= FoundationConstants.Spatial.MinLatitude
        && latitude <= FoundationConstants.Spatial.MaxLatitude;

    public static bool IsValidLongitude(double longitude) =>
        double.IsFinite(longitude)
        && longitude >= FoundationConstants.Spatial.MinLongitude
        && longitude <= FoundationConstants.Spatial.MaxLongitude;

    internal static void EnsureLatitude(double latitude, string propertyName)
    {
        if (!IsValidLatitude(latitude))
        {
            throw new ValidationException(propertyName, "Latitude must be a finite value between -90 and 90 degrees.");
        }
    }

    internal static void EnsureLongitude(double longitude, string propertyName)
    {
        if (!IsValidLongitude(longitude))
        {
            throw new ValidationException(propertyName, "Longitude must be a finite value between -180 and 180 degrees.");
        }
    }

    public override string ToString() =>
        string.Create(CultureInfo.InvariantCulture, $"({Latitude}, {Longitude})");

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Latitude;
        yield return Longitude;
    }
}
