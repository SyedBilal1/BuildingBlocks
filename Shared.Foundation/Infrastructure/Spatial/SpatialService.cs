using NetTopologySuite.Geometries;
using NetTopologySuite.Operation.Valid;
using Shared.Foundation.Common.Constants;
using Shared.Foundation.Common.Extensions;

namespace Shared.Foundation.Infrastructure.Spatial;

/// <summary>
/// Default <see cref="ISpatialService"/>: spherical great-circle math for point distances and point buffers,
/// UTM projection (via <see cref="ICoordinateTransformationProvider"/>) for meter-based geometry operations.
/// </summary>
public sealed class SpatialService(ICoordinateTransformationProvider transformations) : ISpatialService
{
    private const int CircleSegments = 64;
    private const double MaxUtmLatitude = 84;

    public double DistanceInMeters(GeoPoint from, GeoPoint to)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);
        return GeodesicMath.HaversineMeters(from.Latitude, from.Longitude, to.Latitude, to.Longitude);
    }

    public double DistanceInKilometers(GeoPoint from, GeoPoint to) => DistanceInMeters(from, to) / 1000d;

    public double DistanceInMeters(Geometry from, Geometry to)
    {
        var first = ToWgs84(from, nameof(from));
        var second = ToWgs84(to, nameof(to));

        if (first is Point firstPoint && second is Point secondPoint)
        {
            return GeodesicMath.HaversineMeters(firstPoint.Y, firstPoint.X, secondPoint.Y, secondPoint.X);
        }

        var extent = new Envelope(first.EnvelopeInternal);
        extent.ExpandToInclude(second.EnvelopeInternal);
        var utmSrid = GetUtmSrid(extent, nameof(from));
        return transformations.Transform(first, utmSrid).Distance(transformations.Transform(second, utmSrid));
    }

    public GeoPolygon Buffer(GeoPoint center, double radiusMeters)
    {
        ArgumentNullException.ThrowIfNull(center);
        if (!double.IsFinite(radiusMeters) || radiusMeters <= 0)
        {
            throw new ValidationException(nameof(radiusMeters), "Radius must be a finite, positive number of meters.");
        }

        var angularDegrees = GeodesicMath.AngularDistanceDegrees(radiusMeters);
        if (Math.Abs(center.Latitude) + angularDegrees >= FoundationConstants.Spatial.MaxLatitude)
        {
            throw new ValidationException(nameof(radiusMeters), "A geodesic buffer cannot enclose a pole.");
        }

        List<GeoPoint> ring = [with(capacity: CircleSegments)];
        for (var segment = 0; segment < CircleSegments; segment++)
        {
            // Decreasing bearings walk the circle counter-clockwise in longitude/latitude space.
            var bearing = 2 * Math.PI * (CircleSegments - segment) / CircleSegments;
            var (latitude, longitude) = GeodesicMath.Destination(center.Latitude, center.Longitude, bearing, radiusMeters);
            if (!GeoPoint.IsValidLongitude(longitude))
            {
                throw new ValidationException(nameof(radiusMeters), "A geodesic buffer cannot cross the antimeridian.");
            }

            ring.Add(new GeoPoint(latitude, longitude));
        }

        return new GeoPolygon(ring);
    }

    public Geometry Buffer(Geometry geometry, double distanceMeters)
    {
        if (!double.IsFinite(distanceMeters) || distanceMeters < 0)
        {
            throw new ValidationException(nameof(distanceMeters), "Distance must be a finite, non-negative number of meters.");
        }

        var wgs84 = ToWgs84(geometry, nameof(geometry));
        var utmSrid = GetUtmSrid(wgs84.EnvelopeInternal, nameof(geometry));
        var buffered = transformations.Transform(wgs84, utmSrid).Buffer(distanceMeters);
        return transformations.Transform(buffered, geometry.SRID);
    }

    public bool Contains(GeoPolygon polygon, GeoPoint point)
    {
        ArgumentNullException.ThrowIfNull(polygon);
        ArgumentNullException.ThrowIfNull(point);
        var shape = polygon.ToPolygon();
        EnsureUsable(shape, nameof(polygon));
        return shape.Covers(point.ToPoint());
    }

    public bool Contains(Geometry container, Geometry candidate)
    {
        var (first, second) = Align(container, candidate, nameof(container), nameof(candidate));
        return first.Covers(second);
    }

    public bool Intersects(Geometry first, Geometry second)
    {
        var (left, right) = Align(first, second, nameof(first), nameof(second));
        return left.Intersects(right);
    }

    public bool Overlaps(Geometry first, Geometry second)
    {
        var (left, right) = Align(first, second, nameof(first), nameof(second));
        return left.Overlaps(right);
    }

    public BoundingBox GetBoundingBox(Geometry geometry)
    {
        var envelope = ToWgs84(geometry, nameof(geometry)).EnvelopeInternal;
        return new BoundingBox(envelope.MinY, envelope.MinX, envelope.MaxY, envelope.MaxX);
    }

    public SpatialValidationResult Validate(Geometry? geometry)
    {
        var errors = CollectErrors(geometry);
        return errors.Count == 0 ? SpatialValidationResult.Valid : new SpatialValidationResult(errors);
    }

    private List<string> CollectErrors(Geometry? geometry)
    {
        if (geometry is null)
        {
            return ["Geometry is required."];
        }

        if (geometry.IsEmpty)
        {
            return ["Geometry must not be empty."];
        }

        List<string> errors = [];
        if (!transformations.IsRegistered(geometry.SRID))
        {
            errors.Add($"SRID {geometry.SRID} is not a registered coordinate system.");
        }

        if (geometry.SRID == FoundationConstants.Spatial.Wgs84Srid
            && geometry.Coordinates.Any(c => !GeoPoint.IsValidLatitude(c.Y) || !GeoPoint.IsValidLongitude(c.X)))
        {
            errors.Add("WGS 84 coordinates must have latitude in [-90, 90] and longitude in [-180, 180].");
        }

        var validity = new IsValidOp(geometry);
        if (!validity.IsValid)
        {
            errors.Add($"Geometry is not valid: {validity.ValidationError.Message}.");
        }

        return errors;
    }

    private void EnsureUsable(Geometry? geometry, string propertyName)
    {
        ArgumentNullException.ThrowIfNull(geometry, propertyName);
        var errors = CollectErrors(geometry);
        if (errors.Count > 0)
        {
            throw new ValidationException(new Dictionary<string, string[]> { [propertyName] = [.. errors] });
        }
    }

    private Geometry ToWgs84(Geometry? geometry, string propertyName)
    {
        EnsureUsable(geometry, propertyName);
        return transformations.Transform(geometry!, FoundationConstants.Spatial.Wgs84Srid);
    }

    private (Geometry First, Geometry Second) Align(Geometry? first, Geometry? second, string firstName, string secondName)
    {
        EnsureUsable(first, firstName);
        EnsureUsable(second, secondName);
        return (first!, transformations.Transform(second!, first!.SRID));
    }

    private static int GetUtmSrid(Envelope wgs84Extent, string propertyName)
    {
        if (Math.Abs(wgs84Extent.MinY) > MaxUtmLatitude || Math.Abs(wgs84Extent.MaxY) > MaxUtmLatitude)
        {
            throw new ValidationException(propertyName, "Meter-based operations are supported between latitudes 84°S and 84°N.");
        }

        var centre = wgs84Extent.Centre;
        return CoordinateTransformationProvider.GetUtmSrid(centre.Y, centre.X);
    }
}
