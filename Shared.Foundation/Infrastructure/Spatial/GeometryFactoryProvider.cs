using NetTopologySuite;
using NetTopologySuite.Geometries;

namespace Shared.Foundation.Infrastructure.Spatial;

/// <summary>
/// Thread-safe <see cref="IGeometryFactoryProvider"/> backed by <see cref="NtsGeometryServices.Instance"/>.
/// </summary>
public sealed class GeometryFactoryProvider(IOptions<SpatialOptions> options) : IGeometryFactoryProvider
{
    public int DefaultSrid { get; } = options.Value.DefaultSrid;

    public GeometryFactory GetFactory(int? srid = null) =>
        NtsGeometryServices.Instance.CreateGeometryFactory(srid ?? DefaultSrid);
}
