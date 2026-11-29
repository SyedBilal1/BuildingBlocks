using NetTopologySuite.Geometries;
using Shared.Foundation.Domain.ValueObjects.Spatial;

namespace Shared.Foundation.Common.Extensions;

/// <summary>
/// Provider-translatable spatial filters for <see cref="IQueryable{T}"/> (for example
/// <c>IGenericRepository&lt;T&gt;.GetQueryable()</c>). Filter geometries are captured as query parameters.
/// </summary>
public static class SpatialQueryableExtensions
{
    private static readonly MethodInfo IntersectsMethod =
        typeof(Geometry).GetMethod(nameof(Geometry.Intersects), [typeof(Geometry)])!;

    private static readonly MethodInfo WithinMethod =
        typeof(Geometry).GetMethod(nameof(Geometry.Within), [typeof(Geometry)])!;

    private static readonly MethodInfo DistanceMethod =
        typeof(Geometry).GetMethod(nameof(Geometry.Distance), [typeof(Geometry)])!;

    /// <summary>
    /// Keeps rows whose geometry intersects <paramref name="area"/>.
    /// </summary>
    public static IQueryable<T> WhereIntersects<T>(
        this IQueryable<T> query,
        Expression<Func<T, Geometry?>> selector,
        Geometry area)
    {
        ArgumentNullException.ThrowIfNull(area);
        return query.Where(BuildPredicate(selector, body => Expression.Call(body, IntersectsMethod, Capture(area))));
    }

    /// <summary>
    /// Keeps rows whose geometry intersects the box; a fast, index-friendly prefilter for radius searches.
    /// </summary>
    public static IQueryable<T> WhereIntersectsBoundingBox<T>(
        this IQueryable<T> query,
        Expression<Func<T, Geometry?>> selector,
        BoundingBox boundingBox)
    {
        ArgumentNullException.ThrowIfNull(boundingBox);
        return query.WhereIntersects(selector, boundingBox.ToPolygon());
    }

    /// <summary>
    /// Keeps rows whose geometry lies within <paramref name="area"/>.
    /// </summary>
    public static IQueryable<T> WhereWithin<T>(
        this IQueryable<T> query,
        Expression<Func<T, Geometry?>> selector,
        Geometry area)
    {
        ArgumentNullException.ThrowIfNull(area);
        return query.Where(BuildPredicate(selector, body => Expression.Call(body, WithinMethod, Capture(area))));
    }

    /// <summary>
    /// Keeps rows whose geometry is within <paramref name="distance"/> of <paramref name="origin"/>.
    /// The unit is provider-defined: meters for SQL Server <c>geography</c>, SRID units (degrees for 4326) for
    /// <c>geometry</c> columns and SpatiaLite.
    /// </summary>
    public static IQueryable<T> WhereWithinDistance<T>(
        this IQueryable<T> query,
        Expression<Func<T, Geometry?>> selector,
        Geometry origin,
        double distance)
    {
        ArgumentNullException.ThrowIfNull(origin);
        if (!double.IsFinite(distance) || distance < 0)
        {
            throw new ValidationException(nameof(distance), "Distance must be a finite, non-negative number.");
        }

        return query.Where(BuildPredicate(selector, body => Expression.LessThanOrEqual(
            Expression.Call(body, DistanceMethod, Capture(origin)),
            Capture(distance))));
    }

    private static Expression<Func<T, bool>> BuildPredicate<T>(
        Expression<Func<T, Geometry?>> selector,
        Func<Expression, Expression> condition)
    {
        ArgumentNullException.ThrowIfNull(selector);
        var body = selector.Body;
        var predicate = Expression.AndAlso(
            Expression.NotEqual(body, Expression.Constant(null, body.Type)),
            condition(body));

        return Expression.Lambda<Func<T, bool>>(predicate, selector.Parameters);
    }

    private static Expression Capture<TValue>(TValue value) =>
        ((Expression<Func<TValue>>)(() => value)).Body;
}
