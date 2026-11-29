# SharedFoundation - Project Overview

![Target framework](https://img.shields.io/badge/.NET-11.0-512BD4) ![Package version](https://img.shields.io/badge/SharedFoundation-4.0.1-226B45)

| Property | Value |
|----------|-------|
| **Package ID** | `SharedFoundation` |
| **Current Version** | 4.0.1 |
| **Target Framework** | `net11.0` (C# `15.0`) |
| **Solution** | `BuildingBlocks.sln` |
| **Library Project** | `Shared.Foundation/Shared.Foundation.csproj` |
| **Test Project** | `Shared.Foundation.Tests/Shared.Foundation.Tests.csproj` (TUnit on Microsoft.Testing.Platform) |
| **Repository** | `https://github.com/SyedBilal1/BuildingBlocks` |
| **GitHub Packages Feed** | `https://nuget.pkg.github.com/SyedBilal1/index.json` |
| **License** | MIT (`Shared.Foundation/LICENSE.txt`) |

---

## 1. Purpose

`SharedFoundation` (`BuildingBlocks`) is a vendor-neutral `.NET 11` Clean Architecture class library providing shared domain primitives, CQRS/MediatR pipeline behaviors, EF Core persistence (`IUnitOfWork`, `IGenericRepository<T>`, `IRawSqlExecutor`, `IBulkInsertService`), Redis caching, MassTransit messaging, Okta/JWT security, SignalR presence tracking, Aspose.Cells Excel processing, runtime-agnostic script execution contracts, and NetTopologySuite spatial/GIS abstractions.

---

## 2. Solution & Layer Architecture

- **`Shared.Foundation/Domain`** — `BaseEntity`, `AuditableEntity`, `IEntity`, `IAuditableEntity`, `ISoftDeletable`, `ValueObject`, and WGS 84 spatial value objects (`GeoPoint`, `GeoPolygon`, `BoundingBox`). Zero infrastructure dependencies.
- **`Shared.Foundation/Application`** — `IGenericRepository<T>`, `IUnitOfWork` / `IUnitOfWorkFactory`, `IRawSqlExecutor` / `IQueryProvider`, `ICommand` / `IQuery` CQRS markers, MediatR behaviors (`Logging`, `Caching`, `Validation`, `Idempotency`, `Transaction`), `BaseDto` / `AuditableDto`, `BaseAutoMapperProfile`, `IMessageBus`, `ICacheService`, `IExcelService`, `IScriptExecutor`, and spatial interfaces.
- **`Shared.Foundation/Infrastructure`** — `BaseDbContext`, `GenericRepository<T>`, `UnitOfWork`, `NoOpUnitOfWork`, `RawSqlExecutor`, `SqlServerBulkInsertService`, `RedisCacheService`, `MassTransitMessageBus`, `AsposeExcelService`, `BaseNotificationHub`, Okta/JWT handlers, and NetTopologySuite/ProjNET providers.
- **`Shared.Foundation/Common` & `Extensions`** — `GlobalExceptionMiddleware`, `ApplicationLogger<T>`, `Result` / `Result<T>` / `PagedResult<T>`, and unified `IServiceCollection` / `IApplicationBuilder` registration extensions (`AddSharedFoundation`, `AddSharedFoundationWithPersistence<TContext>`, `AddBuildingBlocksSpatial`).
- **`Shared.Foundation.Tests`** — Automated unit and integration tests using `TUnit` and `Microsoft.Testing.Platform`.

---

## 3. Consuming `SharedFoundation`

Copy [../templates/consumer.nuget.config](../templates/consumer.nuget.config) as `nuget.config` in your downstream solution root, configure `GITHUB_USERNAME` and `GITHUB_PACKAGES_TOKEN`, and install:

```bash
dotnet add package SharedFoundation --version 4.0.1
```

```xml
<PackageReference Include="SharedFoundation" Version="4.0.1" />
```

Full local and CI authentication instructions are documented in **[CONSUMING_PACKAGE.md](CONSUMING_PACKAGE.md)** and usage patterns in **[UserGuide.md](UserGuide.md)**.

---

## 4. Versioning, Documentation Sync & CI/CD Pipeline

1. **Single Source of Truth:** `Directory.Build.props` defines `<Version>` across the solution, mirrored in `BuildingBlocks.sln` (`# SolutionVersion: <Version>`) and inherited by `Shared.Foundation/Shared.Foundation.csproj`.
2. **Automated Release Workflow (`.github/workflows/build-version-publish.yml`):**
   - Triggered automatically on pushes to `main`/`master`, version tags (`v*.*.*`), published GitHub Releases, or manual `workflow_dispatch` (`patch` / `minor` / `major` or `version_override`).
   - Runs `.github/scripts/Sync-Version.ps1` to synchronize `Directory.Build.props`, `BuildingBlocks.sln`, `README.md`, `docs/UserGuide.md`, and `docs/ProjectOverview.md`.
   - Restores, builds in `Release`, runs the `Shared.Foundation.Tests` suite, packs `SharedFoundation.<Version>.nupkg` + `.snupkg`, publishes to GitHub Packages, commits synced metadata back with `[skip ci]`, tags `v<Version>`, and attaches `.nupkg` + `.snupkg` to the GitHub Release.

---

## Version History

### v4.0.1 - 2026-11-29

- Merge pull request #2 from SyedBilal1/fix/linux-spatialite-ci

### v4.0.0

- Established centralized `Directory.Build.props` versioning, `PackageId` = `SharedFoundation`, GitHub Packages publishing workflow, consumer `nuget.config` template, and synchronized documentation.
- Relicensed under MIT, removed service-specific dependency-graph contracts, and added opt-in NetTopologySuite spatial/GIS support (`AddBuildingBlocksSpatial`).
