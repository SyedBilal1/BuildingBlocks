using NetTopologySuite.Geometries;

namespace Shared.Foundation.Application.Interfaces.Spatial;

/// <summary>
/// Reprojects geometries between registered coordinate reference systems.
/// </summary>
public interface ICoordinateTransformationProvider
{
    bool IsRegistered(int srid);

    /// <summary>
    /// Returns a reprojected copy of <paramref name="geometry"/>, or the same instance when it already uses <paramref name="targetSrid"/>.
    /// </summary>
    /// <exception cref="Common.Exceptions.ValidationException">The source or target SRID is not registered.</exception>
    TGeometry Transform<TGeometry>(TGeometry geometry, int targetSrid) where TGeometry : Geometry;
}
