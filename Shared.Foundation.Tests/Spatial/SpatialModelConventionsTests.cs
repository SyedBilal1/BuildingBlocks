using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using NetTopologySuite.Geometries;
using Shared.Foundation.Domain.Entities;
using Shared.Foundation.Domain.ValueObjects.Spatial;
using Shared.Foundation.Extensions;
using Shared.Foundation.Infrastructure.Persistence.Spatial;

namespace Shared.Foundation.Tests.Spatial;

public sealed class SpatialModelConventionsTests
{
    private const string OfflineConnectionString =
        "Server=localhost;Database=SpatialModelProbe;Integrated Security=true;TrustServerCertificate=true";

    [Test]
    public async Task ApplySpatialConventions_MapsSqlServerSpatialColumns()
    {
        using var context = new SpatialPlaceDbContext(CreateSqlServerOptions<SpatialPlaceDbContext>(useNetTopologySuite: true));
        var entity = context.Model.FindEntityType(typeof(Place))!;

        await Assert.That(entity.FindProperty(nameof(Place.Location))!.GetColumnType()).IsEqualTo("geography");
        await Assert.That(entity.FindProperty(nameof(Place.Area))!.GetColumnType()).IsEqualTo("geometry");
        await Assert.That(entity.FindProperty(nameof(Place.Entrance))!.GetColumnType()).IsEqualTo("geography");
        await Assert.That(entity.FindProperty(nameof(Place.Route))!.GetColumnType()).IsEqualTo("geography");
        await Assert.That(entity.FindProperty(nameof(Place.Area))!.FindAnnotation("Shared.Foundation:SpatialColumnType")).IsNull();
    }

    [Test]
    public async Task ApplySpatialConventions_PreservesExplicitColumnTypeAndHonoursDefault()
    {
        using var context = new ExplicitColumnContext(CreateSqlServerOptions<ExplicitColumnContext>(useNetTopologySuite: true));
        var entity = context.Model.FindEntityType(typeof(Survey))!;

        await Assert.That(entity.FindProperty(nameof(Survey.Boundary))!.GetColumnType()).IsEqualTo("geography");
        await Assert.That(entity.FindProperty(nameof(Survey.Origin))!.GetColumnType()).IsEqualTo("geometry");
    }

    [Test]
    public async Task UseSharedFoundationSqlServer_RequiresSpatialSwitchForGeometryProperties()
    {
        using var context = new SpatialPlaceDbContext(CreateSqlServerOptions<SpatialPlaceDbContext>(useNetTopologySuite: false));

        await Assert.That(() => context.Model).Throws<InvalidOperationException>();
    }

    private static DbContextOptions<TContext> CreateSqlServerOptions<TContext>(bool useNetTopologySuite)
        where TContext : DbContext
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = OfflineConnectionString,
                ["Database:UseNetTopologySuite"] = useNetTopologySuite.ToString(),
            })
            .Build();

        var builder = new DbContextOptionsBuilder<TContext>();
        builder.UseSharedFoundationSqlServer(configuration);
        return builder.Options;
    }

    public sealed class Survey : BaseEntity
    {
        public Point Origin { get; set; } = null!;

        public GeoPolygon? Boundary { get; set; }
    }

    private sealed class ExplicitColumnContext(DbContextOptions<ExplicitColumnContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Survey>(entity =>
            {
                entity.Property(survey => survey.Origin).HasColumnType("geometry");
                entity.Property(survey => survey.Boundary).HasGeoPolygonConversion();
            });

            modelBuilder.ApplySpatialConventions(Database.ProviderName);
        }
    }
}
