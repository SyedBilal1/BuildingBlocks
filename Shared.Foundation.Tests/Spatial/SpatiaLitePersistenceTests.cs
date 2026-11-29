using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NetTopologySuite.Geometries;
using Shared.Foundation.Common.Extensions;
using Shared.Foundation.Domain.ValueObjects.Spatial;
using Shared.Foundation.Infrastructure.Persistence;
using Shared.Foundation.Infrastructure.RawSql;

namespace Shared.Foundation.Tests.Spatial;

public sealed class SpatiaLitePersistenceTests
{
    private readonly SpatialTestContext _spatial = SpatialTestContext.Create();

    [Test]
    public async Task SpatialColumns_RoundTripThroughUnitOfWork()
    {
        await using var scope = await SpatiaLiteScope.CreateAsync();
        var area = new BoundingBox(51.4, -0.3, 51.6, 0.0).ToPolygon();
        var route = new[] { SpatialPlaceSeed.CentralDepot, SpatialPlaceSeed.NorthHub }.ToLineString();

        var unitOfWork = scope.CreateUnitOfWork();
        await unitOfWork.Repository<Place>().AddAsync(new Place
        {
            Name = "Depot",
            Location = SpatialPlaceSeed.CentralDepot.ToPoint(),
            Area = area,
            Entrance = SpatialPlaceSeed.NorthHub,
            Route = route,
        });
        await unitOfWork.SaveChangesAsync();
        scope.Context.ChangeTracker.Clear();

        var stored = await unitOfWork.Repository<Place>().GetQueryable().AsNoTracking().SingleAsync();

        await Assert.That(stored.Location.SRID).IsEqualTo(4326);
        await Assert.That(stored.Location.ToGeoPoint()).IsEqualTo(SpatialPlaceSeed.CentralDepot);
        await Assert.That(stored.Area!.EqualsExact(area)).IsTrue();
        await Assert.That(stored.Route!.EqualsExact(route)).IsTrue();
        await Assert.That(stored.Entrance).IsEqualTo(SpatialPlaceSeed.NorthHub);
    }

    [Test]
    public async Task WhereIntersectsBoundingBox_FiltersInTheDatabase()
    {
        await using var scope = await SpatiaLiteScope.CreateSeededAsync();
        var query = scope.CreateUnitOfWork().Repository<Place>().GetQueryable().AsNoTracking()
            .WhereIntersectsBoundingBox(place => place.Location, new BoundingBox(51.4, -0.3, 51.6, 0.0));

        var names = await query.Select(place => place.Name).OrderBy(name => name).ToListAsync();

        await Assert.That(query.ToQueryString()).Contains("Intersects");
        await Assert.That(names).IsEquivalentTo(["Central Depot", "North Hub"]);
    }

    [Test]
    public async Task WhereWithin_FiltersByPolygon()
    {
        await using var scope = await SpatiaLiteScope.CreateSeededAsync();
        var greaterArea = SpatialTestContext.Square(-0.6, 51.3, 0.1, 51.7);

        var query = scope.CreateUnitOfWork().Repository<Place>().GetQueryable().AsNoTracking()
            .WhereWithin(place => place.Location, greaterArea);
        var names = await query.Select(place => place.Name).ToListAsync();

        await Assert.That(query.ToQueryString()).Contains("Within");
        await Assert.That(names).IsEquivalentTo(["Central Depot", "North Hub", "Airport Yard"]);
    }

    [Test]
    [Arguments(5_000d, new[] { "Central Depot", "North Hub" })]
    [Arguments(30_000d, new[] { "Central Depot", "North Hub", "Airport Yard" })]
    [Arguments(400_000d, new[] { "Central Depot", "North Hub", "Airport Yard", "Paris Office" })]
    public async Task RadiusSearch_PrefiltersWithBoundingBoxAndRefinesGeodesically(double radiusMeters, string[] expected)
    {
        await using var scope = await SpatiaLiteScope.CreateSeededAsync();
        var center = SpatialPlaceSeed.CentralDepot;

        var candidates = await scope.CreateUnitOfWork().Repository<Place>().GetQueryable().AsNoTracking()
            .WhereIntersectsBoundingBox(place => place.Location, BoundingBox.FromRadius(center, radiusMeters))
            .ToListAsync();
        var names = candidates
            .Where(place => _spatial.Service.DistanceInMeters(center, place.Location.ToGeoPoint()) <= radiusMeters)
            .Select(place => place.Name);

        await Assert.That(names).IsEquivalentTo(expected);
    }

    [Test]
    public async Task WhereIntersects_MatchesStoredPolygons()
    {
        await using var scope = await SpatiaLiteScope.CreateSeededAsync();

        var names = await scope.CreateUnitOfWork().Repository<Place>().GetQueryable().AsNoTracking()
            .WhereIntersects(place => place.Area, SpatialPlaceSeed.CentralDepot.ToPoint())
            .Select(place => place.Name)
            .ToListAsync();

        await Assert.That(names).IsEquivalentTo(["Central Depot"]);
    }

    private sealed class SpatiaLiteScope : IAsyncDisposable
    {
        private readonly SqliteConnection _connection;

        private SpatiaLiteScope(SqliteConnection connection, SpatialPlaceDbContext context)
        {
            _connection = connection;
            Context = context;
        }

        public SpatialPlaceDbContext Context { get; }

        public static async Task<SpatiaLiteScope> CreateAsync()
        {
            if (!IsRunningInCi() && LinuxSpatialiteSqliteResolver.UnavailableReason is { } reason)
            {
                Skip.Test(reason);
            }

            var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();
            var options = new DbContextOptionsBuilder<SpatialPlaceDbContext>()
                .UseSqlite(connection, sqlite => sqlite.UseNetTopologySuite())
                .Options;
            var context = new SpatialPlaceDbContext(options);
            await context.Database.EnsureCreatedAsync();
            return new SpatiaLiteScope(connection, context);
        }

        private static bool IsRunningInCi() =>
            string.Equals(Environment.GetEnvironmentVariable("GITHUB_ACTIONS"), "true", StringComparison.OrdinalIgnoreCase)
            || string.Equals(Environment.GetEnvironmentVariable("CI"), "true", StringComparison.OrdinalIgnoreCase);

        public static async Task<SpatiaLiteScope> CreateSeededAsync()
        {
            var scope = await CreateAsync();
            var unitOfWork = scope.CreateUnitOfWork();
            await unitOfWork.Repository<Place>().AddRangeAsync(SpatialPlaceSeed.Create());
            await unitOfWork.SaveChangesAsync();
            scope.Context.ChangeTracker.Clear();
            return scope;
        }

        public UnitOfWork CreateUnitOfWork() =>
            new(Context, NullLogger<RawSqlExecutor>.Instance, new NoOpBulkInsertService());

        public async ValueTask DisposeAsync()
        {
            await Context.DisposeAsync();
            await _connection.DisposeAsync();
        }
    }
}

internal static class SpatialPlaceSeed
{
    public static GeoPoint CentralDepot { get; } = new(51.5074, -0.1278);

    public static GeoPoint NorthHub { get; } = new(51.5200, -0.1000);

    public static GeoPoint AirportYard { get; } = new(51.4700, -0.4543);

    public static GeoPoint ParisOffice { get; } = new(48.8566, 2.3522);

    public static IReadOnlyList<Place> Create() =>
    [
        new() { Name = "Central Depot", Location = CentralDepot.ToPoint(), Area = SpatialTestContext.Square(-0.14, 51.50, -0.12, 51.51) },
        new() { Name = "North Hub", Location = NorthHub.ToPoint() },
        new() { Name = "Airport Yard", Location = AirportYard.ToPoint() },
        new() { Name = "Paris Office", Location = ParisOffice.ToPoint() },
    ];
}
