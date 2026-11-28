# Review: TAPS.BuildingBlocks

The shared review basis comes with the review request; these rules add what is specific to this repository.

## Rules
R1. Shared.Foundation supplies reusable service-independent abstractions and infrastructure; consuming-service business rules must not become library dependencies (`Shared.Foundation/Shared.Foundation.csproj`, `AGENTS.md`).
R2. A package-content change advances Version and PackageVersion together and records the release in README; incompatible public APIs require an explicit major release (`Shared.Foundation/Shared.Foundation.csproj`, `AGENTS.md`).
R3. Registration goes through AddSharedFoundation with explicit application assemblies, preserving configurable MediatR behaviors and the shared AutoMapper setup (`Shared.Foundation/Extensions/SharedFoundationServiceExtensions.cs`).
R4. Raw SQL execution uses parameter objects and the registered query provider for named queries; preserve enlistment in the current EF transaction (`Shared.Foundation/Infrastructure/RawSql/RawSqlExecutor.cs`).
R5. Transaction behavior recognizes both generic and non-generic commands, excludes queries, and respects ISkipTransaction (`Shared.Foundation/Application/Behaviors/TransactionBehavior.cs`).
R6. Complete and dispose adapter-returned transactions through their adapter so committed, rolled-back and active state stay coherent (`Shared.Foundation/Infrastructure/Persistence/UnitOfWorkTransactionAdapter.cs`).
R7. DependencyGraph V1 messages are shared wire contracts, including package, scope, correlation and stale-generation fields; evolve them additively or publish a new version (`Shared.Foundation/Application/Contracts/DependencyGraph/DependencyGraphContracts.cs`, `AGENTS.md`).
R8. Central exception middleware owns the standardized HTTP error payload and trace ID; retain its exception-type status mapping across service consumers (`Shared.Foundation/Common/Middleware/GlobalExceptionMiddleware.cs`).
R9. Library behavior changes need focused Shared.Foundation tests run locally, because the packaging pipeline does not execute them (`Shared.Foundation.Tests/`, `AGENTS.md`).

## Recurring mistakes
None recorded yet.
