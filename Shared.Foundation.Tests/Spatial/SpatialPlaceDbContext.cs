using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;
using Shared.Foundation.Domain.Entities;
using Shared.Foundation.Domain.ValueObjects.Spatial;
using Shared.Foundation.Infrastructure.Persistence;
using Shared.Foundation.Infrastructure.Persistence.Spatial;

namespace Shared.Foundation.Tests.Spatial;

public sealed class Place : BaseEntity
{
    public string Name { get; set; } = string.Empty;

    public Point Location { get; set; } = null!;

    public Polygon? Area { get; set; }

    public GeoPoint? Entrance { get; set; }

    public LineString? Route { get; set; }
}

internal class SpatialPlaceDbContext(DbContextOptions<SpatialPlaceDbContext> options) : BaseDbContext(options)
{
    public DbSet<Place> Places => Set<Place>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Place>(entity =>
        {
            entity.ToTable("Places");
            // SpatiaLite needs the SRID declared on each column; SQL Server ignores this annotation.
            entity.Property(place => place.Location).HasSrid(4326);
            entity.Property(place => place.Area).HasSrid(4326).HasSpatialColumnType(SpatialColumnType.Geometry);
            entity.Property(place => place.Entrance).HasGeoPointConversion().HasSrid(4326);
            entity.Property(place => place.Route).HasSrid(4326);
        });

        modelBuilder.ApplySpatialConventions(Database.ProviderName);
    }
}
