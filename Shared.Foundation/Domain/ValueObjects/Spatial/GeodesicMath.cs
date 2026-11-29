using Shared.Foundation.Common.Constants;

namespace Shared.Foundation.Domain.ValueObjects.Spatial;

/// <summary>
/// Spherical-earth geodesy on the WGS 84 mean radius.
/// </summary>
internal static class GeodesicMath
{
    private const double EarthRadius = FoundationConstants.Spatial.EarthMeanRadiusMeters;

    public static double ToRadians(double degrees) => degrees * Math.PI / 180d;

    public static double ToDegrees(double radians) => radians * 180d / Math.PI;

    /// <summary>
    /// Great-circle distance in meters using the haversine formula.
    /// </summary>
    public static double HaversineMeters(double latitude1, double longitude1, double latitude2, double longitude2)
    {
        var phi1 = ToRadians(latitude1);
        var phi2 = ToRadians(latitude2);
        var deltaPhi = ToRadians(latitude2 - latitude1);
        var deltaLambda = ToRadians(longitude2 - longitude1);

        var a = Math.Pow(Math.Sin(deltaPhi / 2), 2)
            + Math.Cos(phi1) * Math.Cos(phi2) * Math.Pow(Math.Sin(deltaLambda / 2), 2);

        return 2 * EarthRadius * Math.Asin(Math.Min(1d, Math.Sqrt(a)));
    }

    /// <summary>
    /// Position reached from a start point after travelling a distance on an initial bearing.
    /// The returned longitude is not normalised so callers can detect antimeridian crossings.
    /// </summary>
    public static (double Latitude, double Longitude) Destination(
        double latitude,
        double longitude,
        double bearingRadians,
        double distanceMeters)
    {
        var angular = distanceMeters / EarthRadius;
        var phi1 = ToRadians(latitude);
        var lambda1 = ToRadians(longitude);

        var phi2 = Math.Asin(Math.Sin(phi1) * Math.Cos(angular)
            + Math.Cos(phi1) * Math.Sin(angular) * Math.Cos(bearingRadians));
        var lambda2 = lambda1 + Math.Atan2(
            Math.Sin(bearingRadians) * Math.Sin(angular) * Math.Cos(phi1),
            Math.Cos(angular) - Math.Sin(phi1) * Math.Sin(phi2));

        return (ToDegrees(phi2), ToDegrees(lambda2));
    }

    public static double AngularDistanceDegrees(double distanceMeters) => ToDegrees(distanceMeters / EarthRadius);
}
