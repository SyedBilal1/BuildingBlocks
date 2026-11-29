# SharedFoundation - Project Overview

![Target framework](https://img.shields.io/badge/.NET-11.0-512BD4) ![Package version](https://img.shields.io/badge/SharedFoundation-4.0.1-226B45)

For a `net11.0` service, install **`SharedFoundation`** from GitHub Packages (`https://nuget.pkg.github.com/SyedBilal1/index.json`):

1. Copy [templates/consumer.nuget.config](templates/consumer.nuget.config) into your consuming solution root as `nuget.config`.
2. Set `GITHUB_USERNAME` and `GITHUB_PACKAGES_TOKEN` (`read:packages` classic PAT) — see **[docs/CONSUMING_PACKAGE.md](docs/CONSUMING_PACKAGE.md)** for local & GitHub Actions CI setup.
3. Add the package via CLI or `.csproj`:

```bash
dotnet add package SharedFoundation --version 4.0.1
```

```xml
<PackageReference Include="SharedFoundation" Version="4.0.1" />
```

See the [User Guide](docs/UserGuide.md) and [Upgrading Existing Services](docs/UserGuide.md#4-upgrading-existing-services) before updating an existing service.

## Purpose

**Shared.Foundation** is a comprehensive .NET 11 class library that provides reusable infrastructure and abstractions for microservices architecture. It implements Clean Architecture principles and follows SOLID design patterns to enable rapid development of scalable, maintainable microservices.

This library serves as a **shared foundation layer** that can be consumed by multiple microservices without requiring modification, ensuring consistency and reducing code duplication across your entire microservices ecosystem.

---

## Key Features

### ✓ Clean Architecture Compliance
- Proper separation of concerns across Domain, Application, and Infrastructure layers
- Dependency inversion principle
- Interface-based design for testability
- No business logic coupling

### ✓ Repository Pattern & Unit of Work
- Generic repository with full CRUD operations
- Async/await support throughout
- Transaction management
- IQueryable support for complex queries
- Batch operations and high-performance bulk insert (insert-only) via `IUnitOfWork.BulkInsert`
- **No-Op Unit of Work** for database-free microservices
- **IUnitOfWorkFactory** for creating isolated Unit of Work instances per operation (e.g., per sheet ingestion)
- **Raw SQL execution** with parameterization and transaction support

### ✓ Raw SQL Execution (First-Class Framework Capability)
- **IRawSqlExecutor** interface for parameterized SQL execution
- Full transaction integration with Unit of Work
- Query provider pattern for centralized SQL management
- Support for read (SELECT) and write (INSERT/UPDATE/DELETE) operations
- Strongly-typed result mapping
- Comprehensive logging and telemetry
- SQL injection protection through parameterization
- Works seamlessly with repository operations in same transaction
- No direct DbContext access required

### ✓ Entity Framework Core Integration
- BaseDbContext with audit field tracking
- Soft delete support with global query filters
- Automatic audit field population
- Support for any database provider

### ✓ Redis Distributed Caching
- Multi-project isolation with automatic namespacing
- Connection pooling and fault tolerance
- Batch operations support
- Environment-aware configuration
- High availability support (Sentinel/Cluster)

### ✓ ASP.NET Core Identity (Optional)
- Pluggable authentication system
- User and role management
- Extensible user model
- Complete identity operations

### ✓ JWT Authentication
- Token generation and validation
- Configurable claims
- Secure token signing
- Expiration management

### ✓ SignalR Real-Time Communication
- BaseNotificationHub with authentication and presence tracking
- Automatic connection lifecycle management
- Provider-based scale-out with InMemory, Azure SignalR Service, or Redis backplane
- System.Text.Json serialization (native)
- Query string token extraction for WebSocket authentication

### ✓ Okta Authentication & Authorization
- JWT Bearer authentication with Okta validation
- Scope-based authorization policies
- Configurable claims mapping
- SignalR integration with token extraction
- Automatic policy generation from scopes

### ✓ CORS Configuration
- Environment-aware CORS policies
- SignalR-compatible configuration
- Wildcard support in development
- Dynamic origin configuration
- Preflight caching support

### ✓ MediatR & CQRS Pattern
- Base command and query interfaces (ICommand, IQuery)
- Strongly-typed handlers with generic support
- Pipeline behaviors (Transaction, Validation, Logging, Caching)
- Automatic transaction management for commands
- FluentValidation integration for request validation
- Query result caching with Redis
- Clean Architecture compliance
- Complete handler examples

### ✓ Message Bus (MassTransit)
- `IMessageBus` abstraction over the transport (publish integration events, send commands)
- `IIntegrationEvent` marker interface + `IntegrationEvent` base record (EventId, OccurredOnUtc)
- MassTransit-backed `MassTransitMessageBus` implementation
- Azure Service Bus for deployed and emulator environments; in-memory transport is reserved for isolated tests
- Connection-string hosting for the emulator and managed-identity hosting for Azure
- Targeted sends apply the configured endpoint prefix exactly once
- `MessageBusOptions` bound from the `MessageBus` configuration section
- Consuming services depend on the contract, not on a specific broker package

### ✓ AutoMapper Integration
- Base profile infrastructure
- Easy mapping configuration
- DTO pattern support
- AutoMapper 17.0.0 with built-in DI integration on stable .NET 11

### ✓ Excel Services (Aspose.Cells - Licensed)
- **Fully licensed Aspose.Cells** (Aspose.Total for .NET)
- Automatic license initialization at startup
- Read/write Excel files
- Stream-based operations (no file system coupling)
- DataTable support
- Multiple worksheet support
- No evaluation watermarks or limitations

### ✓ Script Execution Abstractions
- Generic `IScriptExecutor` contract for runtime-agnostic script execution
- `ScriptExecutionRequest` and `ScriptExecutionResult` models
- `ScriptExecutionStatus` enum for standardized outcomes
- Optional `IScriptCatalog` for script discovery and metadata
- `NoOpScriptExecutor` for tests, placeholders, and no-execution services
- Common script exceptions for execution, timeout, and not-found scenarios
- Clean Architecture compliant with no dependency on CPython, Python.NET, IronPython, or any specific scripting engine

### ✓ Spatial / GIS (NetTopologySuite)
- `GeoPoint`, `GeoPolygon`, and `BoundingBox` value objects fixed to WGS 84 (SRID 4326) with coordinate validation
- `ISpatialService` for distances in meters/kilometers, geodesic and projected buffers, containment, intersection/overlap, and validation
- `ICoordinateTransformationProvider` (ProjNET) with WGS 84, Web Mercator, UTM zones, and configurable WKT coordinate systems
- `IGeometrySerializer` for WKT and RFC 7946 GeoJSON; `System.Text.Json` converters for ASP.NET Core
- EF Core spatial columns (`geography`/`geometry`), value converters, and provider-translated query filters
- Opt-in registration with `AddBuildingBlocksSpatial(configuration)`

### ✓ Cross-Cutting Concerns
- Common exceptions
- Result patterns
- Extension methods
- Constants

### ✓ Dependency Injection
- All services registered via extension methods
- No manual service registration required
- Configuration-based setup

---

## Architecture

![Shared.Foundation Project Architecture](Shared.Foundation/nupkg/GuidLine/Shared%20Foundation.png)

### Layer Structure

```
Shared.Foundation/
│
├── Domain/                      # Core domain entities and interfaces
│   ├── Entities/
│   │   ├── BaseEntity          # Base entity with Id
│   │   └── AuditableEntity     # Entity with audit fields (Created/Modified/Deleted)
│   ├── Interfaces/
│   │   ├── IEntity             # Entity marker interface
│   │   ├── IAuditableEntity    # Auditable entity interface
│   │   └── ISoftDeletable      # Soft delete interface
│   └── ValueObjects/
│       ├── ValueObject         # Base class for value objects (DDD)
│       └── Spatial/
│           ├── GeoPoint        # WGS 84 latitude/longitude
│           ├── GeoPolygon      # WGS 84 polygon with holes
│           └── BoundingBox     # WGS 84 rectangle (radius prefilter)
│
├── Application/                 # Application interfaces and abstractions
│   ├── Interfaces/
│   │   ├── Repositories/
│   │   │   └── IGenericRepository<T>  # Generic repository interface
│   │   ├── CQRS/
│   │   │   ├── ICommand / ICommand<T> # Command markers (MediatR IRequest)
│   │   │   ├── IQuery<T>              # Query marker
│   │   │   ├── ICommandHandler / IQueryHandler # Handler markers
│   │   │   └── ISkipTransaction       # Opts a command out of TransactionBehavior
│   │   ├── UnitOfWork/
│   │   │   ├── IUnitOfWork            # Unit of Work (Repository, RawSql, BulkInsert)
│   │   │   ├── IUnitOfWorkFactory     # Creates isolated UoW scopes (per-operation)
│   │   │   ├── IUnitOfWorkScope       # Disposable scope exposing an isolated UoW
│   │   │   └── IUnitOfWorkTransaction # Transaction adapter interface
│   │   ├── RawSql/
│   │   │   ├── IRawSqlExecutor        # Raw SQL execution interface
│   │   │   ├── IQueryProvider         # SQL query management interface
│   │   │   └── RawSqlExecutionResult  # Execution result model
│   │   ├── Scripting/
│   │   │   ├── IScriptExecutor        # Runtime-agnostic script execution interface
│   │   │   ├── IScriptExecutionRequest / IScriptExecutionResult # Execution contracts
│   │   │   └── IScriptCatalog         # Optional script catalog interface
│   │   ├── Messaging/
│   │   │   ├── IMessageBus            # Message bus abstraction
│   │   │   └── IIntegrationEvent      # Integration event marker interface
│   │   ├── Caching/
│   │   │   ├── ICacheService          # Cache service interface
│   │   │   └── ICacheKeyBuilder       # Key builder interface
│   │   ├── Persistence/
│   │   │   └── IBulkInsertService     # High-performance bulk insert (+ BulkInsertOptions)
│   │   ├── Logging/
│   │   │   └── IApplicationLogger<T>  # Structured logging abstraction
│   │   ├── Identity/
│   │   │   └── IIdentityService<TUser> # Identity operations interface
│   │   ├── Security/
│   │   │   └── IJwtTokenService       # JWT token interface
│   │   ├── SignalR/
│   │   │   └── IPresenceTracker        # User presence tracking interface
│   │   └── Spatial/
│   │       ├── ISpatialService            # Distances, buffers, predicates, validation
│   │       ├── IGeometryFactoryProvider   # SRID-bound geometry factories
│   │       ├── ICoordinateTransformationProvider # CRS reprojection
│   │       └── IGeometrySerializer        # WKT / GeoJSON
│   ├── DTOs/
│   │   ├── BaseDto             # Base DTO
│   │   ├── AuditableDto        # Auditable DTO
│   │   └── Scripting/
│   │       ├── ScriptDefinition       # Catalog entry (name, engine, timeout)
│   │       ├── ScriptParameter        # Named script parameter descriptor
│   │       ├── ScriptExecutionRequest # Script execution request model
│   │       ├── ScriptExecutionResult  # Script execution result model
│   │       └── ScriptExecutionStatus  # Status enum (Succeeded/Failed/TimedOut/Cancelled/NotFound/ValidationFailed)
│   ├── Behaviors/                     # MediatR pipeline behaviors (execution order)
│   │   ├── LoggingBehavior            # Request/timing logging
│   │   ├── CachingBehavior            # Caches ICacheableQuery results (+ ICacheableQuery)
│   │   ├── ValidationBehavior         # FluentValidation enforcement
│   │   └── TransactionBehavior        # Wraps commands in a UoW transaction
│   └── Mapping/
│       └── BaseAutoMapperProfile      # AutoMapper base profile
│
├── Infrastructure/              # Infrastructure implementations
│   ├── Persistence/
│   │   ├── BaseDbContext              # EF Core base DbContext
│   │   ├── Repositories/
│   │   │   └── GenericRepository<T>   # Repository implementation
│   │   ├── UnitOfWork                 # Unit of Work implementation
│   │   ├── UnitOfWorkFactory          # Creates isolated UoW scopes
│   │   ├── BulkInsertService          # SqlBulkCopy-based bulk insert
│   │   ├── NoOpBulkInsertService      # No-database bulk insert
│   │   ├── NoOpUnitOfWork             # No-database Unit of Work for API-only services
│   │   ├── UnitOfWorkTransactionAdapter # Transaction adapter with auto-rollback
│   │   └── Spatial/
│   │       ├── SpatialModelBuilderExtensions # ApplySpatialConventions, HasSpatialColumnType
│   │       ├── SpatialValueConverters  # GeoPoint/GeoPolygon column converters
│   │       └── SpatialColumnType       # geography / geometry
│   ├── RawSql/
│   │   ├── RawSqlExecutor             # Raw SQL execution implementation
│   │   ├── QueryProvider              # In-memory query storage
│   │   └── NoOpRawSqlExecutor         # No-database raw SQL executor
│   ├── Scripting/
│   │   ├── NoOpScriptExecutor         # No-execution script executor
│   │   └── InMemoryScriptCatalog      # In-memory script catalog
│   ├── Messaging/
│   │   ├── MassTransitMessageBus      # MassTransit-backed message bus
│   │   ├── IntegrationEvent           # Base integration event record
│   │   └── MessageBusOptions          # Message bus configuration options
│   ├── Caching/
│   │   ├── Services/
│   │   │   └── RedisCacheService      # Redis cache implementation
│   │   ├── KeyBuilders/
│   │   │   └── CacheKeyBuilder        # Key namespace builder
│   │   └── Options/
│   │       └── RedisOptions           # Redis configuration
│   ├── Identity/
│   │   ├── IdentityDbContextBase      # Identity DbContext base
│   │   └── Services/
│   │       └── IdentityService<TUser> # Identity implementation
│   ├── Security/
│   │   ├── Services/
│   │   │   └── JwtTokenService        # JWT implementation
│   │   └── Options/
│   │       ├── JwtOptions             # JWT configuration
│   │       └── OktaOptions            # Okta configuration
│   ├── SignalR/
│   │   ├── BaseNotificationHub        # SignalR hub with auth & presence
│   │   └── PresenceTracker            # In-memory presence tracking
│   ├── Spatial/
│   │   ├── SpatialService             # ISpatialService implementation
│   │   ├── CoordinateTransformationProvider # ProjNET reprojection
│   │   ├── GeometryFactoryProvider    # NetTopologySuite factories
│   │   ├── GeometrySerializer         # WKT / GeoJSON
│   │   ├── SpatialOptions             # "Spatial" configuration
│   │   └── Json/                      # GeoJSON System.Text.Json converters
│   └── Files/
│       ├── Interfaces/
│       │   └── IExcelService          # Excel service interface
│       └── Services/
│           └── AsposeExcelService     # Excel implementation
│
├── Common/                      # Cross-cutting concerns
│   ├── Configuration/
│   │   └── CorsSettings               # CORS configuration model
│   ├── Exceptions/
│   │   ├── DomainException            # Base domain exception
│   │   ├── NotFoundException          # Entity not found
│   │   ├── ValidationException        # Validation error
│   │   ├── BusinessRuleException      # Business rule violation
│   │   ├── ForbiddenException         # Authorization failure
│   │   ├── ScriptExecutionException   # Script execution failure
│   │   ├── ScriptTimeoutException     # Script timeout failure
│   │   └── ScriptNotFoundException    # Script not found failure
│   ├── Constants/
│   │   └── FoundationConstants        # Common constants
│   ├── Logging/
│   │   └── ApplicationLogger<T>       # IApplicationLogger<T> impl (TraceId enrichment)
│   ├── Middleware/
│   │   ├── GlobalExceptionMiddleware  # Maps exceptions to HTTP + JSON payload
│   │   └── GlobalExceptionHandlingOptions # DetailedErrors toggle (ApiSettings)
│   ├── Results/
│   │   ├── Result                     # Operation result
│   │   └── PagedResult<T>             # Paginated result
│   └── Extensions/
│       ├── QueryableExtensions        # IQueryable extensions
│       ├── SpatialQueryableExtensions # Spatial IQueryable filters
│       ├── GeometryConversionExtensions # Value objects ↔ NetTopologySuite
│       ├── StringExtensions           # String helpers
│       └── DateTimeExtensions         # DateTime helpers
│
└── Extensions/                  # Dependency Injection extensions
    ├── SharedFoundationServiceExtensions
    ├── PersistenceServiceExtensions
    ├── RawSqlServiceExtensions        # Raw SQL query provider registration
    ├── ScriptingServiceExtensions     # Scripting abstractions registration
    ├── MessagingServiceExtensions     # MassTransit message bus registration
    ├── RedisCacheServiceExtensions
    ├── LoggingServiceExtensions       # IApplicationLogger registration
    ├── ExceptionHandlingServiceExtensions # Global exception middleware
    ├── IdentityServiceExtensions
    ├── JwtServiceExtensions
    ├── SignalRServiceExtensions       # SignalR provider registration (InMemory/Azure/Redis)
    ├── OktaAuthenticationServiceExtensions
    ├── OktaAuthorizationServiceExtensions
    ├── CorsServiceExtensions
    ├── FileServiceExtensions
    ├── SpatialServiceExtensions       # AddBuildingBlocksSpatial
    └── SharedFoundationOptions
```

---

### Layered Architecture (Dependency Hierarchy)

The library follows Clean Architecture: dependencies point **inward**. `Domain` has no
dependencies; `Application` depends only on `Domain`; `Infrastructure` implements the
`Application` abstractions; the consuming service wires everything together through
`Extensions`. `Common` is cross-cutting and used by every layer.

```mermaid
flowchart TB
    subgraph HOST["Consuming Microservice (API / Worker)"]
        EXT["Extensions/ — DI registration"]
    end

    EXT --> APP
    EXT --> INFRA

    subgraph APP["Application — abstractions"]
        IFACES["Interfaces<br/>UnitOfWork · RawSql · Caching<br/>CQRS · Messaging · Scripting"]
        BEH["Behaviors<br/>Logging → Caching → Validation → Transaction"]
        DTOS["DTOs · Contracts · Mapping"]
    end

    subgraph INFRA["Infrastructure — implementations"]
        PERSIST["Persistence · RawSql"]
        MSG["Messaging (MassTransit)"]
        CACHE["Caching (Redis)"]
        SEC["Security · Identity · SignalR · Files"]
    end

    subgraph DOMAIN["Domain — entities & value objects"]
        ENT["BaseEntity · AuditableEntity · ValueObject"]
    end

    APP --> DOMAIN
    INFRA --> APP
    INFRA --> DOMAIN
    COMMON["Common<br/>Results · Exceptions · Logging · Middleware · Extensions"]
    COMMON -.->|cross-cutting| APP
    COMMON -.->|cross-cutting| INFRA
```

> **Dependency rule:** `Application` never references `Infrastructure`. Handlers and services
> depend on interfaces (`IUnitOfWork`, `IMessageBus`, `ICacheService`, `IScriptExecutor`, …),
> and the concrete implementations are supplied at composition time by the `Add*` extensions.

---

### Message Bus Flow

Integration events flow from a producing service, through the `IMessageBus` abstraction
and the MassTransit transport, to any subscribed consumers. Services depend only on the
`IMessageBus` / `IIntegrationEvent` contracts, so the transport can change between InMemory
(isolated tests) and Azure Service Bus (all deployed environments) without code changes.

```mermaid
flowchart LR
    subgraph Producer["Producing Microservice"]
        H["Command / Query Handler"] --> BUS["IMessageBus"]
        BUS --> MT1["MassTransitMessageBus"]
    end

    MT1 -->|"Publish integration event"| TRANSPORT{{"MassTransit Transport"}}
    MT1 -->|"Send command"| TRANSPORT

    TRANSPORT -.->|"InMemory (tests only)"| INMEM["In-Memory Broker"]
    TRANSPORT -.->|"AzureServiceBus"| ASB["Azure Service Bus"]

    subgraph Consumer["Consuming Microservice(s)"]
        TRANSPORT --> C1["IConsumer&lt;TEvent&gt;"]
        C1 --> WORK["Business Logic"]
    end

    CFG["MessageBusOptions<br/>(MessageBus config section)"] -.->|"selects transport"| TRANSPORT
```

---

### Request Pipeline Flow (MediatR)

Every command/query flows through the registered pipeline behaviors before reaching its
handler. Behaviors run in registration order and unwind in reverse. `TransactionBehavior`
only wraps commands, and skips any request marked `ISkipTransaction`.

```mermaid
sequenceDiagram
    participant C as Controller / Endpoint
    participant M as IMediator
    participant L as LoggingBehavior
    participant Ca as CachingBehavior
    participant V as ValidationBehavior
    participant T as TransactionBehavior
    participant H as Handler

    C->>M: Send(command / query)
    M->>L: invoke
    L->>Ca: next()
    Ca->>V: next() (on cache miss)
    V->>T: next() (when valid)
    Note over T: Commands only.<br/>Bypassed for queries<br/>or ISkipTransaction
    T->>H: next() (inside UoW transaction)
    H-->>T: response
    T-->>V: commit / rollback
    V-->>Ca: response
    Ca-->>L: response (cache populated)
    L-->>M: response (+ timing log)
    M-->>C: response
```

---

### Global Exception Handling Flow

`GlobalExceptionMiddleware` sits early in the pipeline and maps thrown exceptions to a
standardized JSON payload with a correlating `traceId`.

```mermaid
flowchart TB
    REQ["HTTP request"] --> MW["GlobalExceptionMiddleware"]
    MW --> APPCODE["Controller · MediatR · Services"]
    APPCODE -->|throws| MW
    MW --> MAP{"Exception type"}
    MAP -->|ValidationException| S400["400 Validation Failed"]
    MAP -->|UnauthorizedAccessException| S401["401 Unauthorized"]
    MAP -->|ForbiddenException| S403["403 Forbidden"]
    MAP -->|NotFoundException| S404["404 Resource Not Found"]
    MAP -->|BusinessRuleException| S409["409 Business Rule Violation"]
    MAP -->|DomainException| S422["422 Domain Error"]
    MAP -->|unhandled| S500["500 Internal Server Error"]
    S400 & S401 & S403 & S404 & S409 & S422 & S500 --> RESP["JSON { traceId, status, title, errors }"]
```

> The `500` body message is generic unless `ApiSettings:DetailedErrors` is enabled or the
> environment is `Development`; the full exception (with stack trace) is always logged.

Register the shared boundary once and place it before controllers, authentication, and
other request middleware that can throw:

```csharp
builder.Services.AddSharedFoundationExceptionHandling(builder.Configuration);
var app = builder.Build();
app.UseSharedFoundationExceptionHandling();
// Register the remaining request pipeline here.
```

- Controllers, services, repositories, and handlers let unexpected exceptions propagate.
  `LoggingBehavior` records request duration and success in `finally`, but does not log
  the same exception again. The transaction behavior logs commit only after it succeeds.
- Preserve local catches only for recovery, cleanup, or meaningful exception translation.
  Expected Redis/cache-read and invalid-token recovery remains local; unexpected failures
  propagate. Startup and message-consumer failures still belong to their host/transport
  boundaries, not HTTP middleware.
- The existing `{ traceId, status, title, errors }` response contract and mappings are
  unchanged. Buffered partial responses are cleared before writing an error. If a response
  has already started, the boundary logs and rethrows the original exception instead of
  replacing a streaming response.
- Global exception handling does **not** own transactions. `ExecuteInTransactionAsync`
  reuses `ExecuteInRetryableTransactionAsync`: the provider execution strategy owns retries,
  the helper commits on success, rolls back on failure with a non-cancelled cleanup token,
  and always disposes its transaction. Operation/commit failures retain their identity and
  stack; secondary rollback/disposal failures are attached under `Shared.Foundation.*Failure`
  in `Exception.Data` and included in the global structured log, never the response body.
- For manually started transactions, the Unit of Work completes and disposes them.
  Explicit rollback failures, including SQL Server 3903 or completed-transaction errors,
  are not silently suppressed. Transactions returned by `BeginTransactionWithAdapterAsync`
  belong exclusively to the adapter; use its `CommitAsync`/`RollbackAsync` and dispose it.
  Disposing an uncommitted EF relational transaction rolls back pending changes, as described
  in the [EF Core transaction documentation](https://learn.microsoft.com/en-us/ef/core/saving/transactions#controlling-transactions).
- Redis idempotency cleanup retains its local catches so failed response/lock cleanup cannot
  hide the original operation exception. Successful-operation cleanup failures propagate.
- Publish the updated Shared.Foundation package through the existing release pipeline,
  then update all consumer package references together. Editing this source checkout alone
  does not update consumers that reference a previously published NuGet package.

---

## Components Overview

### 1. Domain Layer

**Purpose:** Contains core domain entities and interfaces with no external dependencies.

**Components:**
- `BaseEntity` - Simple entity with Id property
- `AuditableEntity` - Entity with CreatedAt, CreatedBy, ModifiedAt, ModifiedBy, IsDeleted, DeletedAt, DeletedBy
- `IEntity` - Marker interface for entities
- `IAuditableEntity` - Interface for auditable entities
- `ISoftDeletable` - Interface for soft-deletable entities
- `ValueObject` - Base class for implementing value objects following DDD principles

**Responsibilities:**
- Define entity structure
- Provide base classes for domain models
- Support audit tracking
- Support soft delete pattern

---

### 2. Application Layer

**Purpose:** Defines abstractions and interfaces that infrastructure implements.

**Components:**

#### Repository & Unit of Work
- `IGenericRepository<T>` - Generic repository with 15+ operations (GetById, GetAll, Find, Add, Update, Remove, etc.)
- `IUnitOfWork` - Transaction management, repository coordination, and raw SQL execution
- `IUnitOfWorkTransaction` - Transaction adapter for automatic rollback handling
- `IUnitOfWorkFactory` - Creates isolated Unit of Work instances with independent scopes

**Example: Isolated Unit of Work per sheet**
```csharp
await using var scope = unitOfWorkFactory.Create();
var uow = scope.UnitOfWork;

await using var tx = await uow.BeginTransactionWithAdapterAsync(ct);
await uow.Repository<SheetRow>().AddRangeAsync(rows, ct);
await uow.SaveChangesAsync(ct);
await tx.CommitAsync(ct);
```

#### Raw SQL Execution
The library provides first-class support for raw SQL execution with full Clean Architecture compliance:

**IRawSqlExecutor Interface:**
- `ExecuteNonQueryAsync()` - Execute INSERT/UPDATE/DELETE commands
- `ExecuteQueryAsync<T>()` - Execute SELECT queries with strongly-typed results
- `ExecuteScalarAsync<T>()` - Execute scalar queries (COUNT, SUM, etc.)
- `ExecuteByKeyAsync()` - Execute commands using registered query keys
- `ExecuteQueryByKeyAsync<T>()` - Execute queries using registered query keys

**IQueryProvider Interface:**
- `GetQuery(key)` - Retrieve registered SQL query by key
- `RegisterQuery(key, sql)` - Register new SQL query
- `TryGetQuery(key, out sql)` - Safe query retrieval
- `GetAllQueryKeys()` - List all registered queries
- `HasQuery(key)` - Check query existence

**Key Design Principles:**
1. **No Direct DbContext Access** - All SQL execution goes through IUnitOfWork.RawSql
2. **Transaction Integration** - Raw SQL participates in Unit of Work transactions
3. **Security** - Parameterized queries prevent SQL injection
4. **Telemetry** - Comprehensive logging with execution timing
5. **Query Management** - Centralized query storage via IQueryProvider
6. **Type Safety** - Strongly-typed result mapping
7. **Clean Architecture** - Interfaces in Application, implementations in Infrastructure

**When to Use Raw SQL:**
- ✓ Bulk operations (INSERT/UPDATE/DELETE with complex criteria)
- ✓ Data transformation across architectural layers (Raw → Bronze → Silver)
- ✓ Complex multi-table joins with dynamic filtering
- ✓ Database-specific features (CTEs, window functions, MERGE)
- ✓ Performance-critical operations requiring server-side execution
- ✓ Idempotent operations with NOT EXISTS guards

**When NOT to Use Raw SQL:**
- ✗ Simple CRUD operations (use Repository pattern)
- ✗ Operations requiring change tracking
- ✗ Type-safe queries available through LINQ
- ✗ Cross-database portable queries

**Integration with Unit of Work:**
```
IUnitOfWork
    ├── Repository<T>()        // EF Core repository
    ├── RawSql                 // Raw SQL executor
    ├── SaveChangesAsync()     // Commits both repository and raw SQL changes
    └── BeginTransactionAsync() // Transaction wraps both operations
```

#### MediatR & CQRS
The library provides a complete CQRS foundation built on MediatR 15.0.0:

**Command/Query Interfaces:**
- `ICommand` - Marker for commands without return value (void operations)
- `ICommand<TResponse>` - Commands that return a value (e.g., entity ID)
- `IQuery<TResponse>` - Queries that return data (read-only operations)

**Handler Interfaces:**
- `ICommandHandler<TCommand>` - Processes commands without return value
- `ICommandHandler<TCommand, TResponse>` - Processes commands with return value
- `IQueryHandler<TQuery, TResponse>` - Processes queries (read operations)

**Pipeline Behaviors (Execution Order: Logging → Caching → Validation → Transaction):**
1. **TransactionBehavior** - Automatically wraps commands in database transactions:
   - Only applies to commands (ICommand/ICommand<T>), skips queries
   - Commits on success, rolls back on exception
   - Optional IUnitOfWork injection (works with NoOpUnitOfWork)
   - Comprehensive logging of transaction lifecycle

2. **ValidationBehavior** - Validates requests using FluentValidation:
   - Runs all registered validators for request type
   - Throws ValidationException with detailed errors if validation fails
   - Skips when no validators registered
   - Requires FluentValidation package (included)

3. **LoggingBehavior** - Logs request/response execution:
   - Captures request name and execution time using Stopwatch
   - Logs completion with elapsed milliseconds
   - Logs errors with exception details and elapsed time
   - Structured logging ready

4. **CachingBehavior** - Caches query results in Redis:
   - Only applies to queries implementing ICacheableQuery
   - Cache hit returns result without executing handler
   - Cache miss executes handler and caches result
   - Configurable expiration per query
   - Automatic cache key generation

**Supporting Interfaces:**
- `ICacheableQuery` - Marks queries for automatic caching with:
  - `CacheKey` property for unique key generation
  - `CacheExpiration` property for TTL configuration

**Key Features:**
- Minimal abstractions (6 core interfaces)
- Opt-in behaviors (enable/disable per behavior)
- Automatic transaction management
- Request validation out-of-the-box
- Performance monitoring via logging
- Query result caching for performance

#### Caching
- `ICacheService` - 10+ caching operations (Get, Set, Remove, GetOrCreate, batch operations, pattern removal)
- `ICacheKeyBuilder` - Key namespace builder for project isolation

#### Identity
- `IIdentityService<TUser>` - User management (Create, Find, Update, Delete, Roles)

#### Security
- `IJwtTokenService` - JWT operations (Generate, Validate, GetUserId, IsExpired)

#### DTOs & Mapping
- `BaseDto` - Base DTO class
- `AuditableDto` - DTO with audit fields
- `BaseAutoMapperProfile` - Base AutoMapper profile

**Responsibilities:**
- Define contracts (interfaces)
- No implementation details
- Support dependency inversion
- Enable testability

---

### 3. Infrastructure Layer

**Purpose:** Implements all application interfaces with actual infrastructure code.

**Components:**

#### Persistence
- `BaseDbContext` - EF Core DbContext with:
  - Automatic audit field population on save
  - Soft delete implementation
  - Global query filters
  - Extensible by consuming services
  
- `GenericRepository<T>` - Full CRUD implementation:
  - GetByIdAsync, GetAllAsync, FindAsync
  - FirstOrDefaultAsync, GetQueryable
  - AddAsync, AddRangeAsync
  - Update, UpdateRange
  - Remove, RemoveRange
  - CountAsync, AnyAsync
  
- `UnitOfWork` - Transaction coordinator:
  - Repository factory
  - SaveChangesAsync
  - Begin/Commit/Rollback transactions
  - BeginTransactionWithAdapterAsync for automatic rollback
  - Proper disposal

- `UnitOfWorkTransactionAdapter` - Smart transaction wrapper:
  - Automatic rollback on disposal if not committed
  - State tracking (IsCommitted, IsRolledBack, IsActive)
  - Prevents double-commit and invalid operations
  - Both sync and async disposal support
  - Cleaner transaction code without try-catch blocks

- `NoOpUnitOfWork` - No-database Unit of Work implementation:
  - Zero database dependencies
  - Architectural consistency for non-DB microservices
  - Safe no-op operations for SaveChanges and transactions
  - Compatible with CQRS, MediatR, and Clean Architecture patterns
  - Prevents misuse by throwing exception on Repository access
  - Use cases: Azure Data Lake, Fabric Pipeline APIs, external API services

#### Caching (Redis)
- `RedisCacheService` - Full Redis implementation:
  - JSON serialization/deserialization
  - Automatic key namespacing
  - Connection pooling (singleton IConnectionMultiplexer)
  - Fault tolerance (graceful degradation)
  - Batch operations (GetMany, SetMany)
  - Pattern-based removal
  - TTL management
  - Comprehensive logging
  
- `CacheKeyBuilder` - Key namespace builder:
  - Format: `{ProjectName}:{Environment}:{Key}`
  - Pattern building
  - Configurable delimiter
  
- `RedisOptions` - Configuration model with 15+ settings:
  - Connection string, Database, SSL, Timeouts
  - Project isolation settings
  - Connection pooling options

#### Raw SQL
- `RawSqlExecutor` - Complete raw SQL execution implementation:
  - Parameterized query execution via EF Core's ExecuteSqlRawAsync
  - ADO.NET integration for strongly-typed result mapping
  - Automatic participation in Unit of Work transactions
  - Comprehensive logging with execution timing (Stopwatch)
  - SQL truncation for log safety (prevents pollution)
  - Support for scalar, query, and non-query operations
  - Query provider integration for named query execution
  - Secure parameter conversion (anonymous objects, dictionaries, SqlParameter arrays)
  
- `QueryProvider` - Thread-safe query storage:
  - ConcurrentDictionary-based implementation
  - Case-insensitive query keys
  - Register queries at startup or dynamically at runtime
  - Query discovery and validation methods
  - Supports hierarchical naming (e.g., "Module.Operation.Action")
  
- `NoOpRawSqlExecutor` - No-database raw SQL executor:
  - Returns empty results without executing SQL
  - Maintains architectural consistency for non-DB services
  - Compatible with NoOpUnitOfWork
  - Zero overhead implementation

**Transaction Integration:**
```
// Raw SQL participates in same transaction as repository operations
await using var transaction = await _unitOfWork.BeginTransactionWithAdapterAsync();

// Repository operation
var entity = await _unitOfWork.Repository<Product>().GetByIdAsync(id);
entity.Status = "Processed";

// Raw SQL operation (same transaction)
await _unitOfWork.RawSql.ExecuteNonQueryAsync(
    "UPDATE Orders SET Status = @status WHERE ProductId = @productId",
    new { status = "Completed", productId = id }
);

await _unitOfWork.SaveChangesAsync();
await transaction.CommitAsync(); // Commits both operations atomically
```

**Security Features:**
- Parameterization enforced (no string concatenation)
- SQL injection protection
- Parameter type conversion and DBNull handling
- Query validation before execution

**Logging & Telemetry:**
- Pre-execution logging (query preview, parameter count)
- Post-execution logging (rows affected, duration)
- Error logging (exception details, execution time)
- Structured logging ready for Application Insights/OpenTelemetry

#### Identity
- `IdentityDbContextBase<TUser>` - Optional Identity DbContext
- `IdentityService<TUser>` - Complete user management implementation

#### Security
- `JwtTokenService` - JWT implementation:
  - HS256 signing
  - Configurable expiration
  - Claims management
  - Token validation
  
- `JwtOptions` - JWT configuration
- `OktaOptions` - Okta configuration model:
  - Issuer and Audience validation
  - Configurable claim type mappings
  - Scope-based authorization setup
  - Clock skew tolerance

#### SignalR
- `BaseNotificationHub` - Complete SignalR hub implementation:
  - Automatic connection/disconnection lifecycle management
  - User presence tracking integration
  - JWT authentication with [Authorize] attribute
  - Built-in messaging methods (user, group, broadcast)
  - Extensible for custom hub implementations
  
- `PresenceTracker` - In-memory presence tracking:
  - Thread-safe ConcurrentDictionary implementation
  - Tracks multiple connections per user
  - Provides online user lists
  - Automatic cleanup on disconnection
  - Ready for extension with Redis for multi-server scenarios

#### Files
- `AsposeExcelService` - Excel operations:
  - Read Excel from stream
  - Write Excel to stream
  - Support multiple worksheets
  - DataTable conversion
  - Auto-fit columns
  - Header styling

**Responsibilities:**
- Implement all interfaces
- Handle infrastructure concerns
- Provide concrete implementations
- Manage external dependencies

---

### 4. Common Layer

**Purpose:** Provides cross-cutting concerns used throughout the application.

**Components:**

#### Exceptions
- `DomainException` - Base exception
- `NotFoundException` - Entity not found
- `ValidationException` - Validation errors with property-level details
- `BusinessRuleException` - Business rule violations
- `ForbiddenException` - Authorization failures (mapped to HTTP 403)

#### Logging
- `IApplicationLogger<T>` - Structured logging abstraction with trace/correlation enrichment
- `ApplicationLogger<T>` - Default implementation wrapping `ILogger<T>`

#### Middleware
- `GlobalExceptionMiddleware` - Maps exceptions to HTTP status codes and standardized JSON error payloads with TraceId, resolving scoped logging dependencies per request. Detailed messages for unexpected (500) exceptions are controlled by `GlobalExceptionHandlingOptions.DetailedErrors` (bindable from `ApiSettings:DetailedErrors`) or the `Development` environment; mapped domain exceptions always return their real message

#### Options
- `GlobalExceptionHandlingOptions` - Controls `GlobalExceptionMiddleware` behavior:
  - `DetailedErrors` (default `false`) - when `true`, unexpected exceptions return their real message instead of the generic `"An unexpected error occurred."`; stack traces are never exposed

#### Configuration
- `CorsSettings` - CORS configuration model:
  - Allowed origins with environment-based wildcard support
  - AllowCredentials for SignalR compatibility
  - Configurable methods, headers, and exposed headers
  - Preflight caching settings

#### Results
- `Result` - Operation result (success/failure with error messages)
- `Result<T>` - Typed result with return value
- `PagedResult<T>` - Paginated results with metadata

#### Extensions
- `QueryableExtensions` - Pagination, conditional filtering
- `StringExtensions` - IsNullOrEmpty, Truncate, ToCamelCase, ToPascalCase
- `DateTimeExtensions` - IsInPast, IsInFuture, ToUnixTimestamp, StartOfDay, EndOfDay

#### Constants
- `FoundationConstants` - Pagination, date formats, HTTP headers

**Responsibilities:**
- Provide reusable utilities
- Define common patterns
- Support error handling
- Offer convenience methods

---

### 5. Extensions (Dependency Injection)

**Purpose:** Simplify service registration with extension methods.

**Components:**

- `SharedFoundationServiceExtensions`
  - `AddSharedFoundation(configuration, applicationAssemblies)` - MediatR, AutoMapper, shared behaviors, Excel and centralized bundle licensing (2.0.2)
  - `AddSharedFoundationWithPersistence<T>()` - With DbContext

- `PersistenceServiceExtensions`
  - `AddPersistence<TContext>()` - DbContext + UnitOfWork
  - `AddUnitOfWork()` - UnitOfWork only
  - `AddNoOpUnitOfWork()` - No-database Unit of Work for API-only services

- `RawSqlServiceExtensions`
  - `AddQueryProvider(configure)` - Register queries with configuration action
  - `AddQueryProvider(dictionary)` - Register queries from dictionary
  - `AddQueryProvider()` - Empty provider for dynamic registration

- `ScriptingServiceExtensions`
  - `AddScriptingAbstractions()` - Register shared scripting services without a runtime implementation
  - `AddNoOpScriptExecutor()` - Register no-op script execution
  - `AddInMemoryScriptCatalog()` - Register known scripts from code or configuration

- `RedisCacheServiceExtensions`
  - `AddRedisCache()` - Multiple overloads
  - `AddMultipleRedisCaches()` - Multiple instances

- `IdentityServiceExtensions`
  - `AddIdentitySupport<TUser, TContext>()` - Optional Identity

- `JwtServiceExtensions`
  - `AddJwtAuthentication()` - Full JWT auth
  - `AddJwtTokenService()` - Token service only

- `SharedFoundationServiceExtensions`
  - `AddSharedFoundation(configuration, applicationAssemblies)` - One registration with `SharedFoundationOptions` for behavior switches

- `MessagingServiceExtensions`
  - `AddMessageBus()` - MassTransit + `IMessageBus` (in-memory transport by default; pluggable via a configure callback)

- `LoggingServiceExtensions`
  - `AddSharedFoundationLogging()` - Registers the logging abstraction and HttpContext accessor for correlation scopes

- `ExceptionHandlingServiceExtensions`
  - `AddSharedFoundationExceptionHandling()` - Registers middleware dependencies with safe defaults (`DetailedErrors = false`), including scoped logging support
  - `AddSharedFoundationExceptionHandling(configuration, sectionName = "ApiSettings")` - Also binds `GlobalExceptionHandlingOptions` from configuration (reads `ApiSettings:DetailedErrors`)
  - `AddSharedFoundationExceptionHandling(configure)` - Configures `GlobalExceptionHandlingOptions` via a delegate
  - `UseSharedFoundationExceptionHandling()` - Adds global exception middleware to the ASP.NET Core pipeline

- `SignalRServiceExtensions`
  - `AddSignalRWithPresenceTracking()` - Single server setup
  - `AddSignalRWithRedisBackplane()` - Multi-server with Redis scale-out

- `OktaAuthenticationServiceExtensions`
  - `AddOktaAuthentication()` - Okta JWT authentication

- `OktaAuthorizationServiceExtensions`
  - `AddOktaAuthorization()` - Scope-based policies
  - `AddOktaAuthenticationAndAuthorization()` - Both in one call

- `CorsServiceExtensions`
  - `AddDynamicCors()` - Environment-aware CORS
  - `AddAllowAllCors()` - Development only (allow all origins)

- `FileServiceExtensions`
  - `AddAsposeExcel()` - Excel services

- `SharedFoundationOptions`
  - Selects the shared Logging, Caching, Validation, Idempotency and Transaction behaviors; all default to enabled

**Responsibilities:**
- Simplify DI registration
- Ensure proper lifetime management
- Support configuration binding
- Enable fluent API

---

## Technology Stack

### Core Framework
- **.NET 11** - Latest .NET framework
- **C# 15** - Latest language features

### Database & ORM
- **Entity Framework Core 11.0.0** - ORM
- **Microsoft.Data.SqlClient 7.1.2** - SQL Server data provider
- **SQL Server** - Primary database (supports other providers)

### Caching
- **StackExchange.Redis 3.4.35** - Redis client
- **System.Text.Json** - JSON serialization

### Authentication & Security
- **ASP.NET Core Identity 11.0.0** - User management
- **JWT Bearer Authentication 11.0.0** - Token-based auth
- **System.IdentityModel.Tokens.Jwt 8.23.0** - JWT handling

### Real-Time Communication
- **SignalR 11.0.0** - Real-time communication framework
- **Microsoft.Azure.SignalR 1.34.0** - Azure SignalR Service provider
- **SignalR.StackExchangeRedis 11.0.0** - Redis provider option for scale-out

### CQRS & Validation
- **MediatR 15.0.0** - In-process messaging for CQRS
- **FluentValidation 12.2.0** - Fluent validation library

### Messaging
- **MassTransit 8.5.12** - Apache-2.0 open-source message bus abstraction (Azure Service Bus for deployed/emulator environments; InMemory for isolated tests)
- **MassTransit.EntityFrameworkCore 8.5.12** - EF Core outbox support
- **Azure.Messaging.ServiceBus 7.21.0** - Service Bus client version pinned for emulator compatibility (`UseDevelopmentEmulator=true`)
- **Azure.Identity 1.21.0** - Managed-identity credential resolution for Azure Service Bus

### Mapping
- **AutoMapper 17.0.0** - Object-to-object mapping (includes DI integration)

### Excel Processing
- **Aspose.Cells 23.5.0** - Excel file operations

### Spatial / GIS
- **NetTopologySuite 2.6.0** - Geometry model and topology operations
- **NetTopologySuite.IO.GeoJSON4STJ 4.0.0** - RFC 7946 GeoJSON for System.Text.Json
- **ProjNET 2.1.0** - Coordinate reference system transformations
- **Microsoft.EntityFrameworkCore.SqlServer.NetTopologySuite 11.0.0** - SQL Server `geography`/`geometry` mapping

### Dependency Injection
- **Microsoft.Extensions.Options.ConfigurationExtensions 11.0.0** - Options configuration support

---

## Script Execution Abstractions

Shared.Foundation provides generic contracts for services that need to execute scripts while preserving Clean Architecture boundaries. The shared package owns the request/result contracts, status enum, script catalog abstraction, script-specific exceptions, no-op executor, and DI helpers.

Shared.Foundation does **not** host CPython, include Python.NET, include IronPython, manage virtual environments, install script packages, or execute runtime-specific code. Consuming services implement `IScriptExecutor` with their chosen engine, such as Python, PowerShell, R, an external process, or a remote execution service.

For Python/CPython-based microservices, keep Python runtime setup, virtual environment paths, package dependencies, sandboxing, timeout enforcement, process isolation, and security controls inside the microservice. Shared.Foundation only standardizes:

- `IScriptExecutor` for runtime-agnostic execution
- `ScriptExecutionRequest` and `ScriptExecutionResult` for consistent inputs and outputs
- `ScriptExecutionStatus` for normalized outcomes
- `IScriptCatalog` and `InMemoryScriptCatalog` for optional discovery
- `NoOpScriptExecutor` for tests and placeholder services
- `ScriptExecutionException`, `ScriptTimeoutException`, and `ScriptNotFoundException` for common failure paths
- `ScriptingServiceExtensions` for DI registration

This keeps the shared library reusable across scripting engines without introducing runtime-specific dependencies into the foundation package.

---

## Spatial / GIS

Spatial support is opt-in and built on NetTopologySuite. Latitude/longitude value objects are always WGS 84
(SRID 4326); other coordinate systems are handled as NetTopologySuite geometries and reprojected with ProjNET.

### Registration

```csharp
builder.Services.AddBuildingBlocksSpatial(builder.Configuration);
```

```json
{
  "Spatial": {
    "DefaultSrid": 4326,
    "ConfigureHttpJsonOptions": true,
    "CoordinateSystems": { "27700": "PROJCS[\"OSGB 1936 / British National Grid\", ...]" }
  },
  "Database": { "UseNetTopologySuite": true }
}
```

- Registers `IGeometryFactoryProvider`, `ICoordinateTransformationProvider`, `ISpatialService`, and
  `IGeometrySerializer` as singletons. Options are validated at startup: `DefaultSrid` must be WGS 84 (4326),
  Web Mercator (3857), a WGS 84 UTM zone (32601-32660, 32701-32760), or a key in `CoordinateSystems`.
- Adds GeoJSON converters to minimal API and MVC JSON options. Set `ConfigureHttpJsonOptions` to `false` to opt out,
  or call `JsonSerializerOptions.AddSpatialConverters()` directly.
- `Database:UseNetTopologySuite` makes `UseSharedFoundationSqlServer` (and therefore `AddPersistence<TContext>`)
  enable SQL Server spatial types.

### Value objects and operations

| Type / member | Behavior |
|---|---|
| `GeoPoint(latitude, longitude)` | Rejects NaN, infinity, latitude outside ±90 and longitude outside ±180 with `ValidationException` (HTTP 400) |
| `GeoPolygon(exteriorRing, holes)` | Closes rings automatically; needs three distinct positions per ring |
| `BoundingBox` | Inclusive `Contains`/`Intersects`; `FromRadius(center, meters)` gives an index-friendly prefilter |
| `ISpatialService.DistanceInMeters` / `DistanceInKilometers` | Great-circle (haversine) for points; UTM-projected for other geometries |
| `ISpatialService.Buffer` | Geodesic circle for a `GeoPoint`; meter buffer in the local UTM zone for any geometry (input SRID kept) |
| `ISpatialService.Contains` / `Intersects` / `Overlaps` | Boundary-inclusive containment; mismatched SRIDs are reprojected to the first argument |
| `ISpatialService.Validate` | Reports null/empty, unregistered SRID, out-of-range WGS 84 coordinates, and invalid topology |
| `IGeometrySerializer` | WKT read/write and RFC 7946 GeoJSON (GeoJSON output requires SRID 4326) |
| `GeometryConversionExtensions` | `GeoPoint`↔`Point`, `GeoPolygon`↔`Polygon`, `MultiPolygon`, `LineString`, `BoundingBox.ToPolygon()` (X = longitude, Y = latitude, counter-clockwise shells) |

Meter-based geometry operations are limited to latitudes between 84°S and 84°N. Geodesic point buffers cannot
enclose a pole or cross the antimeridian, and bounding boxes cannot cross the antimeridian.

### Persistence and queries

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    base.OnModelCreating(modelBuilder);
    modelBuilder.Entity<Site>(entity =>
    {
        entity.Property(site => site.Footprint).HasSpatialColumnType(SpatialColumnType.Geometry);
        entity.Property(site => site.Entrance).HasGeoPointConversion();
    });
    modelBuilder.ApplySpatialConventions(Database.ProviderName); // geography by default on SQL Server
}
```

Query through the repository so no `DbContext` leaves Infrastructure:

```csharp
var box = BoundingBox.FromRadius(center, radiusMeters);
var candidates = await _unitOfWork.Repository<Site>().GetQueryable().AsNoTracking()
    .WhereIntersectsBoundingBox(site => site.Location, box)
    .ToListAsync(cancellationToken);
var nearby = candidates.Where(site =>
    _spatial.DistanceInMeters(center, site.Location.ToGeoPoint()) <= radiusMeters);
```

`WhereWithinDistance` filters in the database in provider units: meters for SQL Server `geography`, SRID units
for `geometry` columns and SpatiaLite. `WhereIntersects` and `WhereWithin` translate to the provider's spatial
functions and pass filter geometries as parameters.

---

## Raw SQL Execution: Design Decisions & Architectural Rationale

### Why Raw SQL as a First-Class Capability?

While Entity Framework Core's LINQ provides type-safe queries for most scenarios, certain operations require raw SQL:

**Technical Justifications:**
1. **Bulk Operations** - INSERT/UPDATE/DELETE operations affecting thousands of rows with complex business rules exceed LINQ's practical limits
2. **Database-Specific Features** - CTEs, window functions, MERGE statements, and database-specific optimizations not expressible in LINQ
3. **Performance-Critical Operations** - Server-side execution eliminates network round-trips and client-side processing overhead
4. **Medallion Architecture** - Data engineering patterns (Raw → Bronze → Silver transformations) require bulk operations with NOT EXISTS guards
5. **Complex Dynamic Queries** - Runtime-generated filtering, joins, and aggregations that would be convoluted in LINQ

### Architectural Boundaries & Constraints

**Rule: DbContext Must Never Leave Infrastructure Layer**

```
✓ CORRECT:
Application → IUnitOfWork.RawSql → IRawSqlExecutor (interface)
                                  ↓
Infrastructure → RawSqlExecutor → DbContext (hidden)

✗ INCORRECT:
Application → DbContext.Database.ExecuteSqlRawAsync() (violation!)
```

**Design Enforcement:**
- `IUnitOfWork` exposes `IRawSqlExecutor` property (`RawSql`)
- Application layer depends only on interfaces
- Infrastructure layer provides implementations
- DbContext reference stays encapsulated in UnitOfWork/RawSqlExecutor

### Integration with Unit of Work Pattern

**Decision: Raw SQL Must Participate in Unit of Work Transactions**

```csharp
// Pattern: Mixed repository and raw SQL operations in single transaction
await using var transaction = await _unitOfWork.BeginTransactionWithAdapterAsync();

// Repository operation (EF Core change tracking)
var order = await _unitOfWork.Repository<Order>().GetByIdAsync(orderId);
order.Status = "Processing";

// Raw SQL operation (bulk update)
await _unitOfWork.RawSql.ExecuteNonQueryAsync(
    "UPDATE OrderItems SET ProcessedDate = GETDATE() WHERE OrderId = @orderId",
    new { orderId }
);

await _unitOfWork.SaveChangesAsync(); // Commits EF changes
await transaction.CommitAsync();      // Commits all operations atomically
```

**Rationale:**
- Atomic operations across repository and raw SQL
- Rollback affects both EF tracked changes and raw SQL modifications
- Single transaction boundary enforced by Unit of Work
- No separate transaction management required

### Query Provider Pattern: Centralized SQL Management

**Decision: SQL Queries Are Treated as First-Class Assets**

Rather than embedding SQL strings in service code:

```csharp
// ✗ ANTI-PATTERN: SQL embedded in service code
var sql = "INSERT INTO bronze_claims SELECT * FROM raw_claims WHERE ...";
await _unitOfWork.RawSql.ExecuteNonQueryAsync(sql, parameters);
```

We centralize queries with the Query Provider pattern:

```csharp
// ✓ CORRECT: Queries registered at startup
services.AddQueryProvider(provider =>
{
    provider.RegisterQuery("Medallion.Bronze.InsertClaims", SqlQueries.InsertClaims);
    provider.RegisterQuery("Medallion.Silver.DeleteBySegment", SqlQueries.DeleteBySegment);
});

// Usage in service
await _unitOfWork.RawSql.ExecuteByKeyAsync("Medallion.Bronze.InsertClaims", parameters);
```

**Benefits:**
1. **Versioning** - Query versions tracked separately from code
2. **Testability** - Mock query provider for unit tests
3. **Discoverability** - `GetAllQueryKeys()` lists all queries
4. **Reusability** - Same query used across multiple handlers
5. **Maintainability** - SQL changes don't require code recompilation (if loaded externally)
6. **Migration** - Easy to identify and update queries during database schema changes

### Security: Parameterization Enforcement

**Decision: Only Parameterized Queries Allowed**

```csharp
// ✓ SAFE: Parameters are SQL-safe
await _unitOfWork.RawSql.ExecuteNonQueryAsync(
    "DELETE FROM Products WHERE CategoryId = @categoryId",
    new { categoryId = userInput }  // Parameterized
);

// ✗ UNSAFE (won't work with this API - string.Format would be needed):
var sql = $"DELETE FROM Products WHERE CategoryId = {userInput}"; // SQL injection risk!
```

**Implementation:**
- `IRawSqlExecutor` accepts `object? parameters` (anonymous objects, dictionaries, SqlParameter arrays)
- Parameters automatically converted to `SqlParameter[]` with proper type handling
- DBNull substitution for null values
- No string concatenation or interpolation in framework code

**Note:** While `string.Format()` could bypass this protection, consuming code must explicitly choose unsafe patterns. Framework discourages misuse through API design.

### Logging & Telemetry

**Decision: Comprehensive Execution Visibility**

Every raw SQL execution logs:
- **Pre-execution**: SQL preview (truncated), parameter count, result type
- **Post-execution**: Rows affected/returned, execution time (milliseconds)
- **On error**: Exception details, partial execution time, SQL preview

**Rationale:**
- Performance monitoring (identify slow queries)
- Debugging (see actual SQL executed)
- Audit trail (track data modifications)
- OpenTelemetry/Application Insights ready

### Transaction Adapter Pattern

**Decision: Automatic Rollback by Default**

```csharp
// Old style: Manual try-catch
var transaction = await _unitOfWork.BeginTransactionAsync();
try
{
    // operations
    await transaction.CommitAsync();
}
catch
{
    await transaction.RollbackAsync();
    throw;
}

// New style: Auto-rollback via adapter
await using var transaction = await _unitOfWork.BeginTransactionWithAdapterAsync();
// operations
await transaction.CommitAsync(); // Explicit commit, auto-rollback if not reached
```

**Applies to Raw SQL:**
- Raw SQL operations within adapter-managed transaction auto-rollback on failure
- Cleaner code for complex workflows with multiple exit points
- State tracking (`IsCommitted`, `IsRolledBack`, `IsActive`)

### No-Database Services Support

**Decision: Raw SQL Available in NoOpUnitOfWork**

```csharp
// Non-database service still has IUnitOfWork dependency
public class DataLakeService
{
    private readonly IUnitOfWork _unitOfWork;
    
    public async Task ProcessAsync()
    {
        // This returns 0 without hitting a database
        await _unitOfWork.RawSql.ExecuteNonQueryAsync("...", parameters);
    }
}
```

**Rationale:**
- Architectural consistency (all services use IUnitOfWork)
- CQRS/MediatR pattern compatibility (TransactionBehavior works)
- Gradual migration (add database later without changing interfaces)

### When NOT to Use Raw SQL

**Decision: Repository Pattern Is Default**

Use raw SQL only when necessary:
- ✗ Simple CRUD (GetById, Add, Update, Delete) → Use Repository
- ✗ Change-tracked entities → Use Repository
- ✗ Navigation property loading → Use Repository with Include()
- ✗ Cross-database portability needed → Use LINQ

**Enforcement:**
- Documentation emphasizes repository-first approach
- Raw SQL examples focus on bulk/complex scenarios
- Code reviews should challenge unnecessary raw SQL usage

### Implementation Notes

**IQueryProvider Naming:**
The custom `IQueryProvider` interface is fully qualified as `Application.Interfaces.RawSql.IQueryProvider` in implementation files to avoid naming conflicts with `System.Linq.IQueryProvider`. This ensures clean compilation without ambiguous reference errors while maintaining architectural clarity.

**Global Usings:**
All raw SQL types are available via GlobalUsings.cs:
- `Application.Interfaces.RawSql` namespace
- `Infrastructure.RawSql` namespace
- Required BCL types: `System.Data`, `Microsoft.Data.SqlClient`

### Testability

**Decision: Interface-Based Design for Mockability**

```csharp
// Unit test: Mock raw SQL executor
var mockRawSql = new Mock<IRawSqlExecutor>();
mockRawSql
    .Setup(x => x.ExecuteByKeyAsync("Test.Query", It.IsAny<object>(), default))
    .ReturnsAsync(100); // 100 rows affected

var mockUnitOfWork = new Mock<IUnitOfWork>();
mockUnitOfWork.Setup(x => x.RawSql).Returns(mockRawSql.Object);

// Service under test receives mocked dependency
var service = new MyService(mockUnitOfWork.Object);
```

**Benefits:**
- No database required for unit tests
- Fast test execution
- Predictable test data
- Isolated testing of business logic

---

## Design Patterns Implemented

1. **Repository Pattern** - Data access abstraction
2. **Unit of Work Pattern** - Transaction coordination and raw SQL integration
3. **Query Provider Pattern** - Centralized SQL query management (NEW)
4. **Dependency Injection** - Loose coupling
5. **Factory Pattern** - Repository creation
6. **Builder Pattern** - Cache key building
7. **Strategy Pattern** - Cache isolation strategies
8. **Template Method Pattern** - BaseDbContext extensibility
8. **Options Pattern** - Configuration management
9. **Result Pattern** - Operation outcomes
10. **Cache-Aside Pattern** - Caching strategy

---

## SOLID Principles

### Single Responsibility Principle (SRP)
- Each class has one reason to change
- Separate interfaces for different concerns

### Open/Closed Principle (OCP)
- Open for extension (base classes)
- Closed for modification (stable interfaces)

### Liskov Substitution Principle (LSP)
- Derived classes can substitute base classes
- Interface implementations are interchangeable

### Interface Segregation Principle (ISP)
- Small, focused interfaces
- No client forced to depend on unused methods

### Dependency Inversion Principle (DIP)
- Depend on abstractions (interfaces)
- Infrastructure depends on Application layer

---

## Multi-Project Isolation (Redis)

The library supports three isolation strategies for shared Redis infrastructure:

### Strategy 1: Key Namespacing (Default)
- Single Redis instance
- Automatic key prefixing: `{ProjectName}:{Environment}:{Key}`
- Most cost-effective
- **Example:**
  ```
  OrderService:Production:product:123
  InventoryService:Production:product:456
  PaymentService:Staging:transaction:789
  ```

### Strategy 2: Database Separation
- Different Redis databases (0-15) per project
- Configure via `RedisOptions.Database`
- **Example:**
  ```
  OrderService → Database 0
  InventoryService → Database 1
  PaymentService → Database 2
  ```

### Strategy 3: Dedicated Instances
- Separate Redis servers per project
- Maximum isolation, higher cost
- **Example:**
  ```
  OrderService → redis-orders:6379
  InventoryService → redis-inventory:6379
  ```

---

## Target Scenarios

### ✓ Ideal For

1. **Microservices Architecture** - Multiple services sharing foundation
2. **Clean Architecture Projects** - Proper layer separation  
3. **CQRS Applications** - Built-in command/query separation with MediatR
4. **Domain-Driven Design** - Rich domain models with MediatR handlers
5. **API Development** - RESTful services with caching and validation
6. **Multi-Tenant Applications** - Project isolation
7. **Cloud-Native Applications** - Distributed caching with Redis
8. **Enterprise Applications** - Audit tracking, security, and transactions
9. **Rapid Development** - Reusable infrastructure with minimal configuration
10. **Event-Driven Systems** - MediatR for in-process messaging
11. **Database-Free Services** - NoOpUnitOfWork for API gateways, data aggregators
12. **Real-Time Applications** - SignalR integration with command notifications
13. **Medallion Architecture** - Raw SQL for bulk data transformations (Raw → Bronze → Silver)
14. **Data Engineering Services** - Complex ETL operations with raw SQL
15. **High-Performance Operations** - Bulk inserts/updates with server-side execution
16. **Python/CPython Worker Microservices** - Runtime implementation remains in the worker service
17. **Data Transformation Services** - Orchestrate scripts through shared request/result contracts
18. **File Processing Services** - Execute service-owned scripts behind a common abstraction
19. **ML/Analytics Orchestration Services** - Coordinate analytics workflows without runtime coupling
20. **External Script Orchestration Services** - Standardize script execution results across engines

### ✗ Not Suitable For

1. **UI Applications** - No frontend components
2. **Single-Project Solutions** - May be overhead for very small apps
3. **Legacy .NET Framework** - .NET 11 only
4. **Minimal APIs without any infrastructure** - Comprehensive foundation may be excessive
5. **Direct Execution of Untrusted Scripts Without Sandboxing** - Security controls belong in the consuming service
6. **Hosting CPython Inside Shared.Foundation** - Runtime hosting must stay out of the shared package
7. **Runtime-Specific Script Implementations Inside the Shared Package** - Implement engines in consuming microservices

---

## Dependencies

### Required NuGet Packages

| Package | Version | Purpose |
|---------|---------|---------|
| Microsoft.EntityFrameworkCore | 11.0.0 | ORM framework |
| Microsoft.EntityFrameworkCore.Relational | 11.0.0 | Relational database services |
| Microsoft.EntityFrameworkCore.SqlServer | 11.0.0 | SQL Server provider |
| Microsoft.Data.SqlClient | 7.1.2 | SQL Server data provider |
| Microsoft.AspNetCore.Identity.EntityFrameworkCore | 11.0.0 | Identity support |
| Microsoft.AspNetCore.Authentication.JwtBearer | 11.0.0 | JWT auth |
| Microsoft.AspNetCore.SignalR.Common | 11.0.0 | SignalR core |
| Microsoft.AspNetCore.SignalR.Protocols.Json | 11.0.0 | SignalR JSON protocol |
| Microsoft.Azure.SignalR | 1.34.0 | Azure SignalR Service provider |
| Microsoft.AspNetCore.SignalR.StackExchangeRedis | 11.0.0 | SignalR Redis backplane |
| System.IdentityModel.Tokens.Jwt | 8.23.0 | JWT tokens |
| AutoMapper | 17.0.0 | Object mapping and DI registration |
| MediatR | 15.0.0 | In-process messaging |
| FluentValidation | 12.2.0 | Request validation |
| Aspose.Cells | 23.5.0 | Excel operations |
| StackExchange.Redis | 3.4.35 | Redis client |
| Azure.Identity | 1.21.0 | Managed-identity credential resolution for Azure Service Bus |
| Microsoft.Extensions.Options.ConfigurationExtensions | 11.0.0 | Options configuration support |
| NetTopologySuite | 2.6.0 | Geometry model and spatial operations |
| NetTopologySuite.IO.GeoJSON4STJ | 4.0.0 | GeoJSON System.Text.Json converters |
| ProjNET | 2.1.0 | Coordinate system transformations |
| Microsoft.EntityFrameworkCore.SqlServer.NetTopologySuite | 11.0.0 | SQL Server spatial types |

**Note:** All SignalR packages use **System.Text.Json** for native serialization (no Newtonsoft.Json dependencies).

---

## Package Information

- **Package ID:** SharedFoundation
- **Current Version:** 4.0.1
- **Assembly / Root Namespace:** Shared.Foundation
- **Target Framework:** net11.0
- **Language:** C# 15 (latest)
- **License:** MIT (see LICENSE.txt)
- **Authors:** BuildingBlocks Contributors
- **Product:** Shared Foundation Library
- **Repository:** https://github.com/SyedBilal1/BuildingBlocks
- **GitHub Packages Feed:** https://nuget.pkg.github.com/SyedBilal1/index.json
- **Consumer Guide:** [docs/CONSUMING_PACKAGE.md](docs/CONSUMING_PACKAGE.md) ([templates/consumer.nuget.config](templates/consumer.nuget.config))
- **Tags:** clean-architecture, cqrs, mediatr, pipeline-behaviors, repository-pattern, unit-of-work, raw-sql, query-provider, scripting, script-execution, no-database, transaction-adapter, microservices, shared-library, efcore, identity, jwt, automapper, redis, caching, signalr, okta, cors, api-gateway, validation, bulk-operations, spatial, gis, nettopologysuite, geojson, wgs84
- **Package Description:** A reusable, vendor-neutral Clean Architecture foundation library providing common infrastructure and abstractions for microservices. Includes Repository Pattern, Unit of Work (with no-database support), Raw SQL Execution with Query Provider, runtime-agnostic Script Execution Abstractions, EF Core, Identity, JWT, MediatR & CQRS with pipeline behaviors (Transaction, Validation, Logging, Caching), AutoMapper, Redis Caching, SignalR with Presence Tracking, Okta Authentication & Authorization, Aspose.Cells integration, and NetTopologySuite spatial/GIS support (WGS 84 value objects, geodesic operations, EF Core spatial columns, and GeoJSON).

---

## Version History

### v4.0.1 - 2026-11-29

- Merge pull request #2 from SyedBilal1/fix/linux-spatialite-ci

### v4.0.0

- **Breaking:** removed the service-specific dependency-graph messaging contracts (`Shared.Foundation.Application.Contracts`). Services that exchange those messages must define the records in their own contracts assembly before upgrading; keep the same type shapes and `[EntityName]` values so the wire format is unchanged.
- Removed the development-only OpenAPI/trace-context companion package and its solution. `Shared.Foundation` never depended on it.
- Relicensed under MIT and replaced organisation-specific package metadata with neutral values.
- Added opt-in spatial/GIS support built on NetTopologySuite, ProjNET, and EF Core spatial providers. See [Spatial / GIS](#spatial--gis).
- The licensed Aspose XLSX test now runs only when `ASPOSE_TEST_LICENSE_PATH` is set.

### v3.0.2

- Pinned `MassTransit`, `MassTransit.Azure.ServiceBus.Core`, and `MassTransit.EntityFrameworkCore` to `8.5.12` (the latest Apache-2.0 open-source release) instead of `9.3.0`, which requires a commercial Massient license (`MT_LICENSE` / `MT_LICENSE_PATH`) at host startup when configuring Azure Service Bus.

### v3.0.1

- The Foundation pipeline runs tests before packing without requesting an Aspose license. The licensed XLSX test is skipped when no fixture is available. To run it locally, set `ASPOSE_TEST_LICENSE_PATH` to a valid license.

### v3.0.0

- Redis `GetOrCreateAsync` invokes the factory on value-type misses without treating cached `0` or `false` as missing. Pattern removal scans asynchronously and deletes at most 256 keys per request; cancellation does not roll back completed batches.
- Both packages now require .NET 11. Consumers targeting .NET 10 must remain on 2.x until their runtime and build agents are upgraded.
- Updated EF Core, SQL Server, messaging and caching dependencies. Retained Aspose.Cells 23.5.0: licensed XLSX export and reopen were verified on .NET 11.
- Redis batch writes use C# 15 collection expression arguments to reserve space for one task per item. The cache and messaging wire formats are unchanged.
- `ToCamelCase` and `ToPascalCase` no longer allocate a temporary substring when changing the first character. Their casing rules are unchanged.

### v2.0.8
- **Security and dependency remediation release**
  - Upgraded `AutoMapper` to `15.1.4` to address high-severity advisories
  - Upgraded SignalR packages to `10.0.15` and `Microsoft.Azure.SignalR` to `1.34.0`
  - Upgraded `StackExchange.Redis` to `2.13.23` and `Azure.Identity` to `1.17.2`
  - Upgraded `Microsoft.Extensions.DependencyInjection.Abstractions` and `Microsoft.Extensions.Options.ConfigurationExtensions` to `10.0.15` for aligned transitive dependency resolution
  - Added explicit `SQLitePCLRaw.lib.e_sqlite3` `2.1.14` pin in `Shared.Foundation.Tests` and pinned `TUnit` to `1.87.0`

### v2.0.7
- **Version alignment (`2.0.7`)**
  - Incremented `Shared.Foundation` package version to `2.0.7` while keeping the production package free of `Swashbuckle.AspNetCore.SwaggerGen` and `Microsoft.OpenApi` dependencies

### v2.0.6
- **Runtime Aspose.Cells license resolution**
  - Prioritizes runtime Aspose.Cells license files before falling back to embedded resources
  - Supports `RequireAsposeLicense` verification without leaking license contents
  - Removes the placeholder `contentFiles` copy that could overwrite service license files

### v2.0.5
- **Messaging contract expansion**
  - Added an additional source-service change event to the cross-service messaging contracts (removed in 4.0.0)

### v2.0.4
- **Exception-handling centralization and cleanup reliability hardening**
  - Centralized HTTP exception logging while preserving existing error responses
  - Removed redundant exception wrappers and retained primary operation failure context
  - Preserved cleanup diagnostics through structured metadata without masking root exceptions

### v2.0.3
- **Security dependency patch release**
  - Upgraded SignalR packages to `10.0.13` to resolve NU1903 (`Microsoft.AspNetCore.SignalR.Common`)
  - Upgraded `MessagePack` to `2.5.303` for the shared package baseline
  - Added explicit `System.Security.Cryptography.Pkcs` pin to `9.0.21` to remove NU1902/NU1903 transitive vulnerability warnings

### v2.0.2
- **SignalR documentation and package alignment update**
  - Updated provider model guidance to use `SignalR:Provider` (InMemory, Azure, Redis)
  - Added Azure SignalR configuration references (`ConnectionStrings:AzureSignalR`)
  - Package version increment for republish compatibility

### v2.0.1
- **DevOps-compatible centralized Lucky Penny licensing**
  - Resolves the bundle license from `LUCKYPENNY_LICENSE_KEY`, `LuckyPennyLicense:LicenseKey`, or `LuckyPennyLicense:SecretKey`
  - Applies one resolved key to MediatR and AutoMapper through `AddSharedFoundation`
  - Ignores empty values and the literal placeholder `LUCKYPENNY_LICENSE_KEY`
  - Keeps vendor license logs suppressed to avoid exposing decoded license metadata

### v2.0.0
- **Centralized MediatR and AutoMapper registration**
  - Replaced standalone vendor registration helpers with `AddSharedFoundation(configuration, applicationAssemblies)`
  - Added `SharedFoundationOptions` for pipeline behavior switches
  - Requires explicit application assemblies for handler/profile scanning
  - Includes Aspose Excel registration in the shared entry point

### v1.8.7
- **Retry-aware persistence and command transactions**
  - Added `UseSharedFoundationSqlServer()` for centralized SQL Server command timeout and transient retry configuration (`Database:CommandTimeoutSeconds`, `Database:EnableRetryOnFailure`, `Database:MaxRetryCount`, `Database:MaxRetryDelaySeconds`)
  - Added `IUnitOfWork.ExecuteInTransactionAsync()` and updated `TransactionBehavior` to run command handlers inside EF Core provider execution strategies
  - Added `IIdempotentCommand` and `IdempotencyFingerprint` for stable request fingerprinting in consuming services
  - Expanded `GlobalExceptionMiddleware` mappings for concurrency conflicts, database conflicts, SQL timeouts, transient SQL failures, request cancellations, and generic timeouts

### v1.8.1
- **Message bus startup hardening & documentation alignment**
  - Hardened MassTransit host startup with `WaitUntilStarted = true` and bounded 30-second `StartTimeout`/`StopTimeout` for predictable, fail-fast bus lifecycle behavior
  - Corrected the SignalR registration examples to match the implementation: `AddSignalRWithPresenceTracking(IConfiguration)` and `AddSignalRWithRedisBackplane(IConfiguration, redisConnectionString)`
  - Documented `IUnitOfWorkScope` in the Application interface structure and placed `GenericRepository` under `Infrastructure/Persistence/Repositories/`
  - Removed a duplicate AutoMapper entry from the Technology Stack

### v1.8.0
- **Azure Service Bus transport, versioned messaging contracts, targeted command delivery**
  - Azure Service Bus is now the canonical transport for all deployed and emulator environments; InMemory is reserved for isolated tests only
  - Added connection-string hosting path for the local Azure Service Bus Emulator
  - Added managed-identity hosting path via `FullyQualifiedNamespace` for cloud Azure deployments
  - Added direct `Azure.Messaging.ServiceBus 7.18.2` package reference to ensure emulator support (`UseDevelopmentEmulator=true`) regardless of transitive dependency resolution
  - `MessageBusOptions.ResolveQueueName()` applies `EndpointPrefix` exactly once (idempotent)
  - Added versioned cross-service messaging contracts (removed in 4.0.0)
  - Added `MassTransit.EntityFrameworkCore 8.3.0` for EF Core outbox support
  - Added `Azure.Identity 1.14.2` for managed-identity credential resolution

### v1.7.9
- **Message bus abstraction (MassTransit)**
  - Added `IMessageBus` abstraction for publishing integration events and sending commands across microservice boundaries
  - Added `IIntegrationEvent` marker interface and `IntegrationEvent` base record (auto-populated `EventId` and `OccurredOnUtc`)
  - Added MassTransit-backed `MassTransitMessageBus` implementation
  - Added `MessageBusOptions` bound from the `MessageBus` configuration section (Transport, ConnectionString, EndpointPrefix)
  - Added `AddMessageBus()` DI extension; transport selected from configuration
  - Added `MassTransit 8.3.0` package reference

### v1.7.8
- **Configurable detailed error responses**
  - Added `GlobalExceptionHandlingOptions` with a `DetailedErrors` flag consumed by `GlobalExceptionMiddleware`
  - Unexpected (500) exceptions now return their real message when `DetailedErrors` is enabled or the environment is `Development`, and the generic `"An unexpected error occurred."` otherwise
  - Detail exposure is now decoupled from the environment name, giving consistent, per-environment control via `ApiSettings:DetailedErrors` (fixes hosted environments named `dev`/`uat`/`qa` collapsing 500 messages)
  - Mapped domain exceptions continue to return their real messages in all environments; stack traces are never exposed
  - Added `AddSharedFoundationExceptionHandling` overloads accepting `IConfiguration` (binds `ApiSettings` by default) or an options delegate; the parameterless overload remains and defaults to `DetailedErrors = false`

### v1.7.7
- **Authorization and dependency security hardening**
  - Added `ForbiddenException` and mapped it to HTTP 403 in `GlobalExceptionMiddleware`
  - Pinned vulnerable transitive dependencies to patched versions: `MessagePack` `2.5.301` and `SkiaSharp` `2.88.6`

### v1.7.6
- **Version and dependency alignment**
  - Bumped Shared.Foundation package version to `1.7.6`
  - Reverted `Aspose.Cells` dependency to `23.5.0` for compatibility validation

### v1.7.5
- **Global exception middleware DI lifetime fix**
  - Resolved `IApplicationLogger<GlobalExceptionMiddleware>` per request instead of from the middleware constructor
  - Prevents scoped-from-root startup failures when consumers enable `UseSharedFoundationExceptionHandling()`
  - Preserves existing standardized JSON error responses, exception status mapping, structured logging, and TraceId correlation
  - Keeps `IApplicationLogger<T>` scoped for MediatR behaviors and request-aware logging enrichment

### v1.7.4
- **Runtime-agnostic script execution abstractions**
  - Added generic script execution abstractions
  - Added `IScriptExecutor` for runtime-agnostic script execution
  - Added `ScriptExecutionRequest`, `ScriptExecutionResult`, and `ScriptExecutionStatus`
  - Added `IScriptCatalog` and in-memory catalog support
  - Added `NoOpScriptExecutor` for testing and architecture consistency
  - Added script-specific exceptions
  - Added DI extensions for scripting abstractions
  - Intentionally kept CPython/Python.NET implementation out of Shared.Foundation to preserve clean boundaries

### v1.7.3
- **EF Core package alignment**
  - Aligned EF Core runtime, relational, SQL Server provider, and ASP.NET Core Identity EF packages to **10.0.7**
  - Aligned `Microsoft.Extensions.DependencyInjection.Abstractions` and `Microsoft.Extensions.Options.ConfigurationExtensions` to **10.0.7** to avoid downgrade/version skew with EF Core and Identity dependencies
  - Confirmed package restore/build alignment on stable .NET 10 (`net10.0`)

### v1.7.2
- **AutoMapper security remediation and dependency modernization**
  - Upgraded AutoMapper to **15.1.1** to address GHSA-rvv3-g6hj-g44x (NU1903)
  - Removed deprecated `AutoMapper.Extensions.Microsoft.DependencyInjection` dependency because DI registration is included in AutoMapper
  - Confirmed package build/pack alignment on stable .NET 10 (`net10.0`)

### v1.7.1
- **Isolated Unit of Work factory**
  - New `IUnitOfWorkFactory` and `IUnitOfWorkScope` for creating isolated Unit of Work instances per operation (e.g., per-sheet ingestion)
  - Enables independent DbContext scope and transaction boundaries per operation
  - Supports parallel ingestion without cross-sheet transaction locking

### v1.7.0
- **High-performance bulk insert (insert-only)**
  - New `IBulkInsertService` surfaced on `IUnitOfWork.BulkInsert`, optimized with SqlBulkCopy for SQL Server and transaction-aware
  - Insert-only, change-tracking-free path with batch size, timeout, and keep-identity options; falls back to `AddRangeAsync` for other providers
  - No raw SQL exposure for services; NoOp implementation for non-database services

### v1.6.0
- **Production-ready logging & global exception handling**
  - New `IApplicationLogger<T>` abstraction wrapping `ILogger<T>` with trace/correlation enrichment and structured scope support
  - LoggingBehavior and TransactionBehavior now emit structured logs via the new logger
  - Global exception middleware maps domain exceptions to HTTP status codes with standardized JSON payload and TraceId
  - DI helpers: `AddSharedFoundationLogging()`, `AddSharedFoundationExceptionHandling()`, `UseSharedFoundationExceptionHandling()`

### v1.5.1
- **Added per-command opt-out for TransactionBehavior**
  - New `ISkipTransaction` marker lets commands bypass the automatic Unit of Work transaction when needed
  - Default behavior remains unchanged: all commands are transactional unless they implement the marker

### v1.5.0
- **Added Raw SQL Execution as First-Class Framework Capability**
  - IRawSqlExecutor interface with 6 methods:
    - ExecuteNonQueryAsync() - INSERT/UPDATE/DELETE operations
    - ExecuteQueryAsync<T>() - SELECT queries with strongly-typed results
    - ExecuteScalarAsync<T>() - Scalar queries (COUNT, SUM, etc.)
    - ExecuteByKeyAsync() - Execute commands using registered query keys
    - ExecuteQueryByKeyAsync<T>() - Execute queries using registered query keys
  - IQueryProvider interface for centralized SQL query management:
    - GetQuery(key) - Retrieve registered SQL query
    - RegisterQuery(key, sql) - Register new SQL query
    - TryGetQuery(key, out sql) - Safe query retrieval
    - GetAllQueryKeys() - List all registered queries
    - HasQuery(key) - Check query existence
  - Full Unit of Work integration (IUnitOfWork.RawSql property)
  - Transaction support (raw SQL participates in same transaction as repository operations)
  - Security features:
    - Parameterized queries prevent SQL injection
    - DBNull handling for null parameters
    - Parameter type conversion (anonymous objects, dictionaries, SqlParameter arrays)
  - Comprehensive logging and telemetry:
    - Pre-execution logging (SQL preview, parameter count)
    - Post-execution logging (rows affected, duration)
    - Error logging (exception details, execution time)
    - SQL truncation for log safety
  - NoOpRawSqlExecutor for database-free services
  - AddQueryProvider() extension methods (3 overloads)
  - Complete Clean Architecture compliance (no DbContext access in Application layer)
  - ~800 lines of comprehensive documentation
  - Use cases: Medallion architecture, bulk operations, data engineering, ETL
- Enhanced GlobalUsings.cs with Raw SQL namespaces
- Updated all packages to .NET 10 LTS stable versions:
  - SignalR packages: 9.0.0 → 10.0.0 (3 packages)
  - Microsoft.Data.SqlClient: 6.1.1 → 6.1.2
  - System.IdentityModel.Tokens.Jwt: 8.3.1 → 8.4.0
  - FluentValidation: 11.11.0 → 11.12.0
  - StackExchange.Redis: 2.8.16 → 2.8.29

### v1.4.0
- **Added MediatR & CQRS Pattern Support**
  - Base command and query interfaces (ICommand, IQuery<TResponse>)
  - Strongly-typed handler interfaces (ICommandHandler, IQueryHandler)
  - Four pipeline behaviors for cross-cutting concerns:
    - TransactionBehavior: Automatic transaction management for commands
    - ValidationBehavior: FluentValidation integration for request validation
    - LoggingBehavior: Request/response logging with execution time tracking
    - CachingBehavior: Automatic query result caching with Redis
  - AddSharedFoundation(configuration, applicationAssemblies) extension for easy registration
  - ICacheableQuery interface for declarative caching
  - Complete handler examples (commands and queries)
  - ~560 lines of comprehensive documentation
  - Full integration with existing features (UnitOfWork, SignalR, Cache)
- Added FluentValidation support for request validation
- Enhanced GlobalUsings.cs with MediatR namespaces

### v1.3.1
- **Added NoOpUnitOfWork for database-free microservices**
  - Zero database dependencies while maintaining IUnitOfWork interface
  - Full architectural consistency with CQRS and MediatR patterns
  - Safe no-op implementations for SaveChanges and transactions
  - Enables adoption in Azure Data Lake, Fabric Pipeline, and external API services
  - AddNoOpUnitOfWork() extension method for easy registration
  - Prevents misuse by throwing exception on Repository access
  - Compatible with existing Clean Architecture patterns

### v1.3.0
- Added SignalR real-time communication infrastructure
  - BaseNotificationHub with authentication and presence tracking
  - IPresenceTracker interface and in-memory implementation
  - Redis backplane support for multi-server scale-out
  - System.Text.Json native serialization (no Newtonsoft.Json)
  - Query string token extraction for WebSocket authentication
- Added Okta authentication and authorization
  - JWT Bearer authentication with Okta validation
  - Scope-based authorization policies
  - Configurable claims mapping
  - Automatic policy generation from scopes configuration
  - SignalR integration with Okta tokens
- Added CORS configuration extensions
  - Environment-aware CORS policies
  - SignalR-compatible configuration with AllowCredentials
  - Wildcard origin support in development
  - Dynamic origin configuration
- Updated all packages to latest versions (SignalR 9.0.0, EF Core 10.0.0)
- Consolidated all using statements to GlobalUsings.cs for cleaner code
- Fixed all security vulnerabilities (removed Newtonsoft.Json dependencies)

### v1.2.0
- Package infrastructure improvements
- Updated package dependencies

### v1.1.0
- Added Redis distributed caching with multi-project isolation
- StackExchange.Redis integration
- Comprehensive caching operations (10+ methods)
- Cache key namespace builder
- Batch operations support
- Pattern-based removal
- Connection pooling and fault tolerance

### v1.0.0
- Initial release
- Repository Pattern & Unit of Work
- Entity Framework Core base classes
- ASP.NET Core Identity support
- JWT authentication
- AutoMapper integration
- Aspose.Cells Excel services
- Clean Architecture structure
- SOLID principles implementation

---

## Extension Points

The library is designed to be extended by consuming applications:

1. **Custom Entities** - Inherit from BaseEntity or AuditableEntity
2. **Custom DbContext** - Extend BaseDbContext
3. **Custom Repositories** - Implement IGenericRepository<T>
4. **Custom Cache Keys** - Implement ICacheKeyBuilder
5. **Custom Identity** - Extend IdentityDbContextBase
6. **Custom Mappings** - Extend BaseAutoMapperProfile
7. **Custom Exceptions** - Inherit from DomainException
8. **Custom Extensions** - Add your own extension methods
9. **Custom SignalR Hubs** - Extend BaseNotificationHub for real-time features
10. **Custom Presence Tracking** - Implement IPresenceTracker (e.g., Redis-based)
11. **Custom Authorization** - Add policies beyond Okta scopes
12. **Custom CORS Policies** - Extend CorsServiceExtensions for specific requirements
13. **No-Database Services** - Use AddNoOpUnitOfWork() for API-only microservices
14. **Custom Pipeline Behaviors** - Implement IPipelineBehavior<TRequest, TResponse> for MediatR
15. **Custom Commands/Queries** - Implement ICommand or IQuery interfaces

---

## Testing Support

The library is fully testable:

- **Interface-based design** - Easy mocking
- **No static dependencies** - Fully injectable
- **Async throughout** - Proper async testing
- **Separation of concerns** - Unit test individual layers

**Example:**
```csharp
// Mock ICacheService for testing
var mockCache = new Mock<ICacheService>();
mockCache
    .Setup(x => x.GetAsync<Product>("product:1", default))
    .ReturnsAsync(expectedProduct);
```

---

## Performance Characteristics

### Repository Operations
- **Database queries:** 50-200ms (typical)
- **With caching:** 1-5ms (50-200x faster)

### Caching Operations
- **Cache hit:** 1-5ms
- **Cache miss + DB:** 50-200ms
- **Batch operations:** ~10ms for 100 items

### Connection Pooling
- **Redis:** Single IConnectionMultiplexer (singleton)
- **SignalR:** Provider-based scale-out (Azure SignalR Service or Redis), with InMemory for single-node/local scenarios
- **EF Core:** DbContext per request (scoped)

### SignalR Performance
- **Connection establishment:** 50-100ms (with authentication)
- **Message delivery:** 1-10ms (in-memory)
- **Azure SignalR service hop latency:** network-dependent (typically low double-digit ms)
- **Redis backplane latency:** 5-20ms additional (when Redis provider is selected)
- **Presence tracking:** <1ms (in-memory)

---

## Security Features

- ✓ **SSL/TLS support** for Redis
- ✓ **Password authentication** for Redis
- ✓ **JWT token signing** with HS256
- ✓ **Okta JWT Bearer authentication** with token validation
- ✓ **Scope-based authorization** policies
- ✓ **SignalR authentication** with [Authorize] attribute
- ✓ **CORS protection** with environment-aware policies
- ✓ **Configurable token expiration** and clock skew
- ✓ **Query string token extraction** for WebSocket connections
- ✓ **Raw SQL parameterization** - SQL injection protection
- ✓ **DBNull handling** for null parameters in raw SQL
- ✓ **Admin operations control** (Redis)
- ✓ **Connection timeout protection**
- ✓ **Audit trail** (Created/Modified tracking)
- ✓ **Soft delete** support
- ✓ **HTTPS metadata validation** for production
- ✓ **No vulnerable dependencies** (removed Newtonsoft.Json)

---

## Cloud Compatibility

Works seamlessly with:

- ✓ **Azure Redis Cache**
- ✓ **AWS ElastiCache**
- ✓ **Google Cloud Memorystore**
- ✓ **Azure SQL Database**
- ✓ **AWS RDS**
- ✓ **Self-hosted infrastructure**
- ✓ **Kubernetes deployments**
- ✓ **Docker containers**

---

## Support & Documentation

### Available Documentation
- **[docs/CONSUMING_PACKAGE.md](docs/CONSUMING_PACKAGE.md)** - NuGet feed setup (`templates/consumer.nuget.config`), local PAT authentication, and GitHub Actions CI setup
- **[docs/UserGuide.md](docs/UserGuide.md)** - Quick-start installation, host registration (`AddSharedFoundation`), architectural rules, and upgrade guide
- **[docs/ProjectOverview.md](docs/ProjectOverview.md)** - Solution overview, layer architecture, and automated CI/CD release pipeline summary
- **README.md** - Comprehensive architectural reference (this document)
- Inline XML documentation (`Shared.Foundation.xml`) and Source Link symbols in `SharedFoundation` NuGet packages

### Getting Help
1. Check the usage guide
2. Review code examples
3. Check inline XML documentation
4. Contact support team

---

## Future Roadmap

Potential enhancements for future versions:

- [ ] MongoDB repository support
- [ ] PostgreSQL optimizations
- [ ] Redis-based presence tracking for SignalR (distributed)
- [ ] SignalR streaming support
- [ ] Additional OAuth providers (Azure AD, Auth0)
- [ ] Message queue abstractions (RabbitMQ, Azure Service Bus)
- [ ] Blob storage abstractions (Azure, AWS S3)
- [ ] OpenTelemetry integration
- [ ] Health checks library
- [ ] API versioning helpers
- [ ] Rate limiting abstractions
- [ ] GraphQL support
- [ ] WebSocket compression support
- [ ] SignalR client SDK wrappers

---

## Summary

**Shared.Foundation** is a production-ready, enterprise-grade foundation library that:

✓ Accelerates microservice development  
✓ Ensures consistency across projects  
✓ Implements best practices and patterns  
✓ Provides complete isolation for multi-project scenarios  
✓ Supports modern cloud architectures  
✓ Follows Clean Architecture and SOLID principles  
✓ Includes real-time communication with SignalR  
✓ Integrates with Okta for enterprise authentication  
✓ Supports multi-server scale-out via Azure SignalR Service or Redis provider  
✓ Provides secure CORS configuration for web clients  
✓ Includes raw SQL execution with query provider pattern  
✓ Supports both database-driven and database-free microservices  
✓ Provides CQRS with MediatR and pipeline behaviors  
✓ Includes automatic transaction management and validation  
✓ Is fully documented and tested  
✓ Requires minimal configuration  
✓ Scales horizontally  
✓ Uses native System.Text.Json (no vulnerable dependencies)  
✓ Targets .NET 11 applications

**Use this library when you need a solid, reusable foundation for your microservices architecture with real-time capabilities, raw SQL execution for bulk operations, CQRS pattern support, and enterprise authentication.**
