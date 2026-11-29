# SharedFoundation - User Guide

![Target framework](https://img.shields.io/badge/.NET-11.0-512BD4) ![Package version](https://img.shields.io/badge/SharedFoundation-4.0.1-226B45)

- **Package ID:** `SharedFoundation`
- **Current Version:** 4.0.1
- **Target Framework:** `net11.0` (`LangVersion` `15.0`, `Nullable` `enable`)
- **Assembly & Root Namespace:** `Shared.Foundation`
- **GitHub Packages Feed:** `https://nuget.pkg.github.com/SyedBilal1/index.json`

---

## 1. Quick Start: Installing `SharedFoundation`

1. Copy [../templates/consumer.nuget.config](../templates/consumer.nuget.config) into the root of your consuming solution as **`nuget.config`**.
2. Set `GITHUB_USERNAME` and `GITHUB_PACKAGES_TOKEN` (classic GitHub PAT with `read:packages` scope). For full local developer and GitHub Actions CI instructions, see **[CONSUMING_PACKAGE.md](CONSUMING_PACKAGE.md)**.
3. Add `SharedFoundation` to your `.NET 11` project:

```bash
dotnet add package SharedFoundation --version 4.0.1
```

Or add the `PackageReference` directly to your `.csproj`:

```xml
<ItemGroup>
  <PackageReference Include="SharedFoundation" Version="4.0.1" />
</ItemGroup>
```

---

## 2. Host & Dependency Injection Setup (`Program.cs`)

Register `SharedFoundation` **once** per microservice host in `Program.cs`. Never add duplicate `AddMediatR(...)` or `AddAutoMapper(...)` registrations alongside `AddSharedFoundation`.

### Database-Backed Microservice (`AddSharedFoundationWithPersistence<TContext>`)

```csharp
using Shared.Foundation.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSharedFoundationWithPersistence<AppDbContext>(
    builder.Configuration,
    connectionStringName: "DefaultConnection",
    typeof(ApplicationAssemblyMarker).Assembly);

builder.Services.AddSharedFoundationExceptionHandling(builder.Configuration);
builder.Services.AddDynamicCors(builder.Configuration, "AppCorsPolicy");

var app = builder.Build();

app.UseSharedFoundationExceptionHandling();
app.UseCors("AppCorsPolicy");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
```

### Database-Free / Orchestration Microservice (`AddNoOpUnitOfWork`)

```csharp
using Shared.Foundation.Extensions;

builder.Services.AddSharedFoundation(
    builder.Configuration,
    typeof(ApplicationAssemblyMarker).Assembly);
builder.Services.AddNoOpUnitOfWork();
builder.Services.AddSharedFoundationExceptionHandling(builder.Configuration);
```

### Opt-In Modules

| Capability | Registration Extension |
|------------|------------------------|
| Persistence (`IUnitOfWork`, `IGenericRepository<T>`, `IRawSqlExecutor`, `IBulkInsertService`) | `AddPersistence<TContext>(configuration, "DefaultConnection")` |
| Centralized SQL Query Registry (`IQueryProvider`) | `AddQueryProvider(provider => provider.RegisterQuery("Key", sql))` |
| Redis Distributed Caching (`ICacheService`) | `AddRedisCache(configuration.GetSection("RedisOptions"))` |
| MassTransit Messaging (`IMessageBus`) | `AddMessageBus(configuration, bus => { ... })` |
| Okta JWT + Scope Policies | `AddOktaAuthenticationAndAuthorization(configuration)` |
| SignalR + Presence Tracking (`IPresenceTracker`) | `AddSignalRWithPresenceTracking(configuration)` |
| Spatial / GIS (`ISpatialService`, `IGeometrySerializer`, GeoJSON) | `AddBuildingBlocksSpatial(configuration)` |
| Runtime-Agnostic Scripting (`IScriptExecutor`) | `AddScriptingAbstractions()` / `AddNoOpScriptExecutor()` |

---

## 3. Core Architectural Rules for Consumers

1. **Strict `DbContext` Boundary:** Keep `YourDbContext : BaseDbContext` inside `Infrastructure`. Never inject `DbContext` or `DbSet<T>` into Controllers, Minimal APIs, SignalR Hubs, or Application handlers—always inject `IUnitOfWork` (or `IUnitOfWorkFactory` for isolated parallel scopes).
2. **Repository & Transactions (`IGenericRepository<T>` + `TransactionBehavior`):**
   - Resolve repositories via `_unitOfWork.Repository<TEntity>()`.
   - `ICommand` / `ICommand<TResponse>` handlers automatically run inside `IUnitOfWork.ExecuteInTransactionAsync` via `TransactionBehavior` (implement `ISkipTransaction` on commands that must opt out).
   - For manual transactions outside command handlers, use `await using var tx = await _unitOfWork.BeginTransactionWithAdapterAsync(ct);`.
3. **Parameterized Raw SQL (`IRawSqlExecutor`):** Execute set-based SQL through `_unitOfWork.RawSql` passing parameters via anonymous objects (`new { id }`) or `SqlParameter[]`. Never interpolate runtime values into SQL strings.
4. **Global Exception Middleware:** Let domain/application exceptions (`ValidationException`, `NotFoundException`, `BusinessRuleException`, `ForbiddenException`, `DomainException`) bubble to `UseSharedFoundationExceptionHandling()` for standardized `{ traceId, status, title, errors }` HTTP responses.

---

## 4. Upgrading Existing Services

- **From `Shared.Foundation` (`<= 4.0.0`) to `SharedFoundation`:** Replace `<PackageReference Include="Shared.Foundation" ... />` with `<PackageReference Include="SharedFoundation" Version="4.0.1" />` and ensure your root `nuget.config` maps `SharedFoundation*` to `github` (see [CONSUMING_PACKAGE.md](CONSUMING_PACKAGE.md)). C# `using Shared.Foundation.*;` imports remain unchanged.
- **From `2.x` (`net10.0`) to `3.x`/`4.x` (`net11.0`):** Upgrade target framework to `net11.0` (`LangVersion` `15.0`), keep MassTransit on Apache-2.0 `8.5.12`, and define any service-specific messaging contracts in your service's own contracts assembly (removed from Foundation in `v4.0.0`).

---

## Related Documentation

- **[CONSUMING_PACKAGE.md](CONSUMING_PACKAGE.md)** — NuGet feed setup, local PAT env vars, and GitHub Actions CI authentication
- **[ProjectOverview.md](ProjectOverview.md)** — Architecture summary, module breakdown, and CI/CD release pipeline overview
- **[../README.md](../README.md)** — Full component reference and design rationale
- **[../templates/consumer.nuget.config](../templates/consumer.nuget.config)** — Ready-to-copy consumer `nuget.config`

---

## Version History

### v4.0.1 - 2026-11-29

- Merge pull request #2 from SyedBilal1/fix/linux-spatialite-ci

### v4.0.0

- Published package under `PackageId` = `SharedFoundation` on GitHub Packages (`https://nuget.pkg.github.com/SyedBilal1/index.json`) with centralized `Directory.Build.props` versioning, XML documentation, Source Link, embedded PDBs, and `.snupkg` symbol packages.
- **Breaking (from 3.x):** Removed service-specific dependency-graph messaging contracts (`Shared.Foundation.Application.Contracts`), relicensed under MIT, and added opt-in NetTopologySuite spatial/GIS support (`AddBuildingBlocksSpatial`).
