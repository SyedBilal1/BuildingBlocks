using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Shared.Foundation.Common.Extensions;
using Shared.Foundation.Domain.ValueObjects.Spatial;
using Shared.Foundation.Extensions;
using Shared.Foundation.Infrastructure.Persistence;
using Shared.Foundation.Infrastructure.RawSql;
using Testcontainers.MsSql;
using TUnit.Core.Interfaces;

namespace Shared.Foundation.Tests.Spatial;

[ClassDataSource<SqlServerSpatialFixture>(Shared = SharedType.PerTestSession)]
public sealed class SqlServerSpatialPersistenceTests(SqlServerSpatialFixture fixture)
{
    [Test]
    public async Task EnsureCreated_UsesGeographyAndGeometryColumns()
    {
        await using var context = await CreateContextAsync();

        var columns = (await CreateUnitOfWork(context).RawSql.ExecuteQueryAsync<SpatialColumn>(
                "SELECT COLUMN_NAME AS Name, DATA_TYPE AS DataType FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = @table",
                new { table = "Places" }))
            .ToDictionary(column => column.Name, column => column.DataType);

        await Assert.That(columns["Location"]).IsEqualTo("geography");
        await Assert.That(columns["Entrance"]).IsEqualTo("geography");
        await Assert.That(columns["Route"]).IsEqualTo("geography");
        await Assert.That(columns["Area"]).IsEqualTo("geometry");
    }

    [Test]
    public async Task SpatialColumns_RoundTripThroughUnitOfWork()
    {
        await using var context = await CreateContextAsync();
        var unitOfWork = CreateUnitOfWork(context);
        var area = new BoundingBox(51.4, -0.3, 51.6, 0.0).ToPolygon();
        var route = new[] { SpatialPlaceSeed.CentralDepot, SpatialPlaceSeed.NorthHub }.ToLineString();

        await unitOfWork.Repository<Place>().AddAsync(new Place
        {
            Name = "Depot",
            Location = SpatialPlaceSeed.CentralDepot.ToPoint(),
            Area = area,
            Entrance = SpatialPlaceSeed.NorthHub,
            Route = route,
        });
        await unitOfWork.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var stored = await unitOfWork.Repository<Place>().GetQueryable().AsNoTracking().SingleAsync();

        await Assert.That(stored.Location.SRID).IsEqualTo(4326);
        await Assert.That(stored.Location.ToGeoPoint()).IsEqualTo(SpatialPlaceSeed.CentralDepot);
        await Assert.That(stored.Area!.EqualsExact(area)).IsTrue();
        await Assert.That(stored.Route!.EqualsExact(route)).IsTrue();
        await Assert.That(stored.Entrance).IsEqualTo(SpatialPlaceSeed.NorthHub);
    }

    [Test]
    [Arguments(5_000d, new[] { "Central Depot", "North Hub" })]
    [Arguments(30_000d, new[] { "Central Depot", "North Hub", "Airport Yard" })]
    public async Task WhereWithinDistance_UsesMetersOnGeography(double radiusMeters, string[] expected)
    {
        await using var context = await CreateContextAsync(seed: true);

        var query = CreateUnitOfWork(context).Repository<Place>().GetQueryable().AsNoTracking()
            .WhereWithinDistance(place => place.Location, SpatialPlaceSeed.CentralDepot.ToPoint(), radiusMeters);
        var names = await query.Select(place => place.Name).ToListAsync();

        await Assert.That(query.ToQueryString()).Contains("STDistance");
        await Assert.That(names).IsEquivalentTo(expected);
    }

    [Test]
    public async Task WhereIntersectsBoundingBoxAndWhereWithin_FilterInTheDatabase()
    {
        await using var context = await CreateContextAsync(seed: true);
        var places = CreateUnitOfWork(context).Repository<Place>().GetQueryable().AsNoTracking();

        var inBox = await places
            .WhereIntersectsBoundingBox(place => place.Location, new BoundingBox(51.4, -0.3, 51.6, 0.0))
            .Select(place => place.Name)
            .ToListAsync();
        var inArea = await places
            .WhereWithin(place => place.Location, SpatialTestContext.Square(-0.6, 51.3, 0.1, 51.7))
            .Select(place => place.Name)
            .ToListAsync();

        await Assert.That(inBox).IsEquivalentTo(["Central Depot", "North Hub"]);
        await Assert.That(inArea).IsEquivalentTo(["Central Depot", "North Hub", "Airport Yard"]);
    }

    private async Task<SpatialPlaceDbContext> CreateContextAsync(bool seed = false)
    {
        Skip.When(fixture.ConnectionString is null, fixture.UnavailableReason ?? "SQL Server container is unavailable.");

        var connection = new SqlConnectionStringBuilder(fixture.ConnectionString)
        {
            InitialCatalog = $"spatial_{Guid.NewGuid():N}",
        };
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = connection.ConnectionString,
                ["Database:UseNetTopologySuite"] = "true",
            })
            .Build();
        var options = new DbContextOptionsBuilder<SpatialPlaceDbContext>();
        options.UseSharedFoundationSqlServer(configuration);

        var context = new DisposableDatabaseContext(options.Options);
        await context.Database.EnsureCreatedAsync();
        if (seed)
        {
            var unitOfWork = CreateUnitOfWork(context);
            await unitOfWork.Repository<Place>().AddRangeAsync(SpatialPlaceSeed.Create());
            await unitOfWork.SaveChangesAsync();
            context.ChangeTracker.Clear();
        }

        return context;
    }

    private static UnitOfWork CreateUnitOfWork(SpatialPlaceDbContext context) =>
        new(context, NullLogger<RawSqlExecutor>.Instance, new NoOpBulkInsertService());

    private sealed class SpatialColumn
    {
        public string Name { get; set; } = string.Empty;

        public string DataType { get; set; } = string.Empty;
    }

    private sealed class DisposableDatabaseContext(DbContextOptions<SpatialPlaceDbContext> options)
        : SpatialPlaceDbContext(options)
    {
        public override async ValueTask DisposeAsync()
        {
            await Database.EnsureDeletedAsync();
            await base.DisposeAsync();
        }
    }
}

public sealed class SqlServerSpatialFixture : IAsyncInitializer, IAsyncDisposable
{
    private const string Image = "mcr.microsoft.com/mssql/server:2022-latest";

    private MsSqlContainer? _container;

    public string? ConnectionString { get; private set; }

    public string? UnavailableReason { get; private set; }

    public async Task InitializeAsync()
    {
        try
        {
            _container = new MsSqlBuilder(Image).Build();
            await _container.StartAsync();
            ConnectionString = _container.GetConnectionString();
        }
        catch (Exception exception)
        {
            // Docker is optional for local runs; tests report this reason when they skip.
            UnavailableReason = $"SQL Server container could not start: {exception.Message}";
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
    }
}
