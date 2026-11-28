using NetTopologySuite.Geometries;

namespace Shared.Foundation.Application.Interfaces.Spatial;

/// <summary>
/// Supplies NetTopologySuite geometry factories bound to a spatial reference identifier (SRID).
/// </summary>
public interface IGeometryFactoryProvider
{
    /// <summary>
    /// SRID used when none is specified (WGS 84 / 4326 unless configured otherwise).
    /// </summary>
    int DefaultSrid { get; }

    GeometryFactory GetFactory(int? srid = null);
}
