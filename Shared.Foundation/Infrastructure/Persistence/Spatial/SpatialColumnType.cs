namespace Shared.Foundation.Infrastructure.Persistence.Spatial;

/// <summary>
/// SQL Server spatial column flavour.
/// </summary>
public enum SpatialColumnType
{
    /// <summary>
    /// Ellipsoidal (round-earth) <c>geography</c>; distances and areas are in meters.
    /// </summary>
    Geography,

    /// <summary>
    /// Planar <c>geometry</c>; distances and areas are in SRID units.
    /// </summary>
    Geometry,
}
