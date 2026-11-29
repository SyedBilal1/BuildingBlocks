using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using NetTopologySuite.Geometries;
using Shared.Foundation.Common.Extensions;

namespace Shared.Foundation.Infrastructure.Persistence.Spatial;

/// <summary>
/// Stores a <see cref="GeoPoint"/> in a spatial <see cref="Point"/> column (SRID 4326).
/// </summary>
public sealed class GeoPointToPointConverter() : ValueConverter<GeoPoint, Point>(
    point => point.ToPoint(),
    point => point.ToGeoPoint());

/// <summary>
/// Stores a <see cref="GeoPolygon"/> in a spatial <see cref="Polygon"/> column (SRID 4326).
/// </summary>
public sealed class GeoPolygonToPolygonConverter() : ValueConverter<GeoPolygon, Polygon>(
    polygon => polygon.ToPolygon(),
    polygon => polygon.ToGeoPolygon());
