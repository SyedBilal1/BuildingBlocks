using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetTopologySuite.Geometries;

namespace Shared.Foundation.Infrastructure.Persistence.Spatial;

/// <summary>
/// EF Core model configuration for NetTopologySuite spatial columns.
/// </summary>
public static class SpatialModelBuilderExtensions
{
    private const string SpatialColumnTypeAnnotation = "Shared.Foundation:SpatialColumnType";
    private const string SqlServerProviderName = "Microsoft.EntityFrameworkCore.SqlServer";

    /// <summary>
    /// Overrides the SQL Server column type that <see cref="ApplySpatialConventions"/> assigns to this property.
    /// </summary>
    public static PropertyBuilder<TProperty> HasSpatialColumnType<TProperty>(
        this PropertyBuilder<TProperty> builder,
        SpatialColumnType columnType)
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.HasAnnotation(SpatialColumnTypeAnnotation, columnType.ToString());
    }

    /// <summary>
    /// Stores a <see cref="GeoPoint"/> property (nullable or not) in a spatial point column.
    /// </summary>
    public static PropertyBuilder HasGeoPointConversion(this PropertyBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.HasConversion(new GeoPointToPointConverter());
    }

    /// <summary>
    /// Stores a <see cref="GeoPolygon"/> property (nullable or not) in a spatial polygon column.
    /// </summary>
    public static PropertyBuilder HasGeoPolygonConversion(this PropertyBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.HasConversion(new GeoPolygonToPolygonConverter());
    }

    /// <summary>
    /// On SQL Server, maps every spatial property (NetTopologySuite types and converted spatial value objects)
    /// without an explicit column type to <c>geography</c> or <c>geometry</c>. Other providers are left unchanged.
    /// Call at the end of <c>OnModelCreating</c>, after entity configuration, passing <c>Database.ProviderName</c>.
    /// </summary>
    public static ModelBuilder ApplySpatialConventions(
        this ModelBuilder modelBuilder,
        string? providerName,
        SpatialColumnType defaultColumnType = SpatialColumnType.Geography)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        var isSqlServer = string.Equals(providerName, SqlServerProviderName, StringComparison.Ordinal);

        foreach (var property in modelBuilder.Model.GetEntityTypes().SelectMany(entityType => entityType.GetProperties()))
        {
            var storeClrType = property.GetValueConverter()?.ProviderClrType ?? property.ClrType;
            var requestedType = property.FindAnnotation(SpatialColumnTypeAnnotation)?.Value as string;
            property.RemoveAnnotation(SpatialColumnTypeAnnotation);

            if (!isSqlServer
                || !typeof(Geometry).IsAssignableFrom(storeClrType)
                || (requestedType is null && property.FindAnnotation(RelationalAnnotationNames.ColumnType) is not null))
            {
                continue;
            }

            var columnType = requestedType is null ? defaultColumnType : Enum.Parse<SpatialColumnType>(requestedType);
            property.SetColumnType(columnType == SpatialColumnType.Geography ? "geography" : "geometry");
        }

        return modelBuilder;
    }
}
