using System.Diagnostics.CodeAnalysis;
using NetTopologySuite.Geometries;
using ProjNet.CoordinateSystems;
using ProjNet.CoordinateSystems.Transformations;
using Shared.Foundation.Common.Constants;

namespace Shared.Foundation.Infrastructure.Spatial;

/// <summary>
/// ProjNET-backed <see cref="ICoordinateTransformationProvider"/> for WGS 84, Web Mercator, WGS 84 UTM zones,
/// and any coordinate systems configured in <see cref="SpatialOptions.CoordinateSystems"/>.
/// </summary>
public sealed class CoordinateTransformationProvider : ICoordinateTransformationProvider
{
    private const int UtmNorthBaseSrid = 32600;
    private const int UtmSouthBaseSrid = 32700;
    private const int UtmZoneCount = 60;

    private static readonly CoordinateTransformationFactory TransformationFactory = new();

    private readonly ConcurrentDictionary<int, CoordinateSystem> _coordinateSystems;
    private readonly ConcurrentDictionary<(int Source, int Target), MathTransform> _transforms = new();
    private readonly IGeometryFactoryProvider _geometryFactories;

    public CoordinateTransformationProvider(IGeometryFactoryProvider geometryFactories, IOptions<SpatialOptions> options)
    {
        _geometryFactories = geometryFactories;
        _coordinateSystems = new ConcurrentDictionary<int, CoordinateSystem>
        {
            [FoundationConstants.Spatial.Wgs84Srid] = GeographicCoordinateSystem.WGS84,
            [FoundationConstants.Spatial.WebMercatorSrid] = ProjectedCoordinateSystem.WebMercator,
        };

        var factory = new CoordinateSystemFactory();
        foreach (var (srid, wkt) in options.Value.CoordinateSystems)
        {
            _coordinateSystems[srid] = factory.CreateFromWkt(wkt);
        }
    }

    /// <summary>
    /// SRIDs that are available without configuration.
    /// </summary>
    public static bool IsBuiltIn(int srid) =>
        srid is FoundationConstants.Spatial.Wgs84Srid or FoundationConstants.Spatial.WebMercatorSrid
        || TryGetUtmZone(srid, out _, out _);

    /// <summary>
    /// WGS 84 UTM SRID (326xx north, 327xx south) for the zone containing the position.
    /// </summary>
    public static int GetUtmSrid(double latitude, double longitude)
    {
        var zone = Math.Clamp((int)Math.Floor((longitude + 180d) / 6d) + 1, 1, UtmZoneCount);
        return (latitude >= 0 ? UtmNorthBaseSrid : UtmSouthBaseSrid) + zone;
    }

    public bool IsRegistered(int srid) => TryGetCoordinateSystem(srid, out _);

    public TGeometry Transform<TGeometry>(TGeometry geometry, int targetSrid) where TGeometry : Geometry
    {
        ArgumentNullException.ThrowIfNull(geometry);
        if (geometry.SRID == targetSrid)
        {
            return geometry;
        }

        var transform = _transforms.GetOrAdd(
            (geometry.SRID, targetSrid),
            static (key, provider) => TransformationFactory
                .CreateFromCoordinateSystems(provider.GetCoordinateSystem(key.Source), provider.GetCoordinateSystem(key.Target))
                .MathTransform,
            this);

        var copy = (TGeometry)_geometryFactories.GetFactory(targetSrid).CreateGeometry(geometry);
        copy.Apply(new MathTransformFilter(transform));
        return copy;
    }

    private CoordinateSystem GetCoordinateSystem(int srid) =>
        TryGetCoordinateSystem(srid, out var coordinateSystem)
            ? coordinateSystem
            : throw new ValidationException("srid", $"SRID {srid} is not a registered coordinate system.");

    private bool TryGetCoordinateSystem(int srid, [NotNullWhen(true)] out CoordinateSystem? coordinateSystem)
    {
        if (_coordinateSystems.TryGetValue(srid, out coordinateSystem))
        {
            return true;
        }

        if (TryGetUtmZone(srid, out var zone, out var north))
        {
            coordinateSystem = _coordinateSystems.GetOrAdd(srid, _ => ProjectedCoordinateSystem.WGS84_UTM(zone, north));
            return true;
        }

        return false;
    }

    private static bool TryGetUtmZone(int srid, out int zone, out bool north)
    {
        north = srid is > UtmNorthBaseSrid and <= UtmNorthBaseSrid + UtmZoneCount;
        var south = srid is > UtmSouthBaseSrid and <= UtmSouthBaseSrid + UtmZoneCount;
        zone = north ? srid - UtmNorthBaseSrid : south ? srid - UtmSouthBaseSrid : 0;
        return north || south;
    }

    private sealed class MathTransformFilter(MathTransform transform) : ICoordinateSequenceFilter
    {
        public bool Done => false;

        public bool GeometryChanged => true;

        public void Filter(CoordinateSequence seq, int i)
        {
            var x = seq.GetX(i);
            var y = seq.GetY(i);
            transform.Transform(ref x, ref y);
            seq.SetX(i, x);
            seq.SetY(i, y);
        }
    }
}
