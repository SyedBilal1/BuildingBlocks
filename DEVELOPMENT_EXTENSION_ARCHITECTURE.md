# Development Extension Architecture: `SharedFoundation.ContractGate`

## 1. Purpose of the Project

`SharedFoundation.ContractGate` is an isolated, development-only .NET 10 class library in the `TAPS.BuildingBlocks` workspace that extends `Shared.Foundation` with the functionality introduced in Azure DevOps PR 63554 (`contract-gate/adoption` -> `dev`, merge commit `8b27f104999fa82bf41810e7d6b4dde6638577f8`, source commit `b0ac70e3fbe79a10c7c1aef20adff52dce981525`, base commit `de7e3f56ace40d934661d14edee9590b02a45a93`).

The primary architectural goal is:
- **Preserve `Shared.Foundation` (`v2.0.7`) free of Swashbuckle/OpenApi dependencies** for its normal promotion lifecycle across `dev`, `qa`, `uat`, and `prod`.
- **Isolate the PR 63554 capabilities** (`TraceContextMiddleware`, `UseSharedFoundationTraceContext`, and `OktaBearerOpenApiExtensions.AddSharedFoundationOktaSecurity`) in a dedicated library (`SharedFoundation.ContractGate`) that references `Shared.Foundation` one-way (`SharedFoundation.ContractGate -> Shared.Foundation`).
- **Enforce both build/package isolation and fail-closed runtime environment guards** so that the development-only extension is available in `Development` / `dev` environments and excluded from `QA`, `UAT`, and `Production`.

---

## 2. PR 63554 Complete Analysis

### 2.1 Provenance
- **Pull Request:** Azure DevOps PR 63554 (`https://dev.azure.com/TransRe/TAPS/_git/TAPS.BuildingBlocks/pullrequest/63554`)
- **Source Branch:** `refs/heads/contract-gate/adoption` (`b0ac70e3fbe79a10c7c1aef20adff52dce981525`)
- **Target Branch:** `refs/heads/dev` (`de7e3f56ace40d934661d14edee9590b02a45a93`)
- **Merge Commit:** `8b27f104999fa82bf41810e7d6b4dde6638577f8`
- **Commits in PR:**
  1. `4a8182f` — `feat(shared-foundation): add trace context middleware and Okta OpenAPI security, bump to 2.1.0`
  2. `b0ac70e` — `docs(shared-foundation): document the 2.1.0 changes and their impact, and test the trace header`

### 2.2 Detailed Change-Impact Matrix

| File / Class | Existing Behavior (`Shared.Foundation` `2.0.6`) | PR 63554 Change | Dependencies | Recommended Destination | Compatibility Impact |
|---|---|---|---|---|---|
| `Shared.Foundation/Common/Middleware/TraceContextMiddleware.cs` (Added) | No W3C `traceparent` parser or `X-Trace-Id` response header middleware in `Shared.Foundation`. `GlobalExceptionMiddleware` and `ApplicationLogger<T>` read `HttpContext.TraceIdentifier` directly. | Adds `TraceContextMiddleware` (`TraceIdHeader = "X-Trace-Id"`): parses W3C `traceparent` (`^00-(?<traceId>[0-9a-f]{32})-[0-9a-f]{16}-[0-9a-f]{2}$`, rejecting all-zero trace IDs), sets `HttpContext.TraceIdentifier`, writes `X-Trace-Id` via `Response.OnStarting`, opens `TraceId` logger scope, and logs `HTTP {Method} {Path} responded {StatusCode} in {ElapsedMs} ms trace_id={TraceId}` (`Error` for 5xx, `Information` otherwise). | `Microsoft.AspNetCore.Http`, `Microsoft.Extensions.Logging` | **`SharedFoundation.ContractGate`** (`Common/Middleware/TraceContextMiddleware.cs`) | Zero impact on `Shared.Foundation` `2.0.6`. Preserves exact namespace (`Shared.Foundation.Common.Middleware`) and cooperates with `GlobalExceptionMiddleware` and `ApplicationLogger<T>` via `HttpContext.TraceIdentifier`. |
| `Shared.Foundation/Extensions/TraceContextExtensions.cs` (Added) | Not present in `Shared.Foundation` `2.0.6`. | Adds `UseSharedFoundationTraceContext(this IApplicationBuilder app)` to register `TraceContextMiddleware` before `UseSharedFoundationExceptionHandling()`. | `TraceContextMiddleware`, `IApplicationBuilder`, `IHostEnvironment` | **`SharedFoundation.ContractGate`** (`Extensions/TraceContextExtensions.cs`) | Zero impact on `Shared.Foundation` `2.0.6`. Extended with fail-closed `Development` / `dev` guard when `EnforceEnvironmentGuard` is enabled or `IHostEnvironment` overload is used. |
| `Shared.Foundation/Extensions/OktaBearerOpenApiExtensions.cs` (Added) | `Shared.Foundation` `2.0.6` has no dependency on `Swashbuckle.AspNetCore.SwaggerGen` or `Microsoft.OpenApi`. | Adds `OktaBearerOpenApiExtensions.AddSharedFoundationOktaSecurity(this SwaggerGenOptions options)` (`SchemeName = "Bearer"`), registering HTTP `bearer` JWT security scheme, root security requirement, and `AnonymousOperationFilter` marking `[AllowAnonymous]` or endpoints without `[Authorize]` as `security: [{}]`. | `Swashbuckle.AspNetCore.SwaggerGen` (`10.1.7`), `Microsoft.OpenApi` (`2.9.0`), `Microsoft.AspNetCore.Authorization` | **`SharedFoundation.ContractGate`** (`Extensions/OktaBearerOpenApiExtensions.cs`) | Keeps `Swashbuckle.AspNetCore.SwaggerGen` `10.1.7` and `Microsoft.OpenApi` `2.9.0` out of production `Shared.Foundation`, preventing forced Swashbuckle 10 upgrades on `Shared.Foundation` consumers (such as `TAPS.Pricing` on `dev`, which uses `Swashbuckle.AspNetCore` `8.0.0`). |
| `Shared.Foundation/Shared.Foundation.csproj` (Modified) | `Version` `2.0.6`, no Swashbuckle/OpenApi package references. | Bumped `Version` to `2.1.0` and added `Swashbuckle.AspNetCore.SwaggerGen` `10.1.7` + `Microsoft.OpenApi` `2.9.0`. | NuGet package graph | **Keep Swashbuckle/OpenApi out of `Shared.Foundation` (`2.0.7`)**. Dependencies placed in `SharedFoundation.ContractGate/SharedFoundation.ContractGate.csproj` (`2.0.7`). | Preserves `Shared.Foundation` (`2.0.7`) NuGet dependency graph unchanged across `dev`, `qa`, `uat`, and `prod`. |
| `Shared.Foundation/GlobalUsings.cs` (Modified) | Standard `Shared.Foundation` global usings. | Added `System.Text.RegularExpressions`, `Microsoft.OpenApi`, and `Swashbuckle.AspNetCore.SwaggerGen`. | Internal to project compilation | **`SharedFoundation.ContractGate/GlobalUsings.cs`** (`Shared.Foundation/GlobalUsings.cs` left untouched) | Zero impact on `Shared.Foundation`. |
| `Shared.Foundation.Tests/TraceContextMiddlewareTests.cs` (Added) | Not present in `Shared.Foundation.Tests`. | 6 unit/integration tests (11 test cases with `[Arguments]`) covering completion log, `TraceId` scope, 500 error level, pipeline order with `GlobalExceptionMiddleware`, and real `TestServer` `traceparent` / `X-Trace-Id` handling. | `TUnit`, `Microsoft.AspNetCore.TestHost` `10.0.7` | **`SharedFoundation.ContractGate.Tests/TraceContextMiddlewareTests.cs`** | Verifies 100% behavioral parity with PR 63554 without modifying `Shared.Foundation.Tests`. |
| `Shared.Foundation.Tests/OktaBearerOpenApiExtensionsTests.cs` (Added) | Not present in `Shared.Foundation.Tests`. | 2 integration tests generating an OpenAPI v3 JSON document via Swashbuckle and verifying root `Bearer` scheme and `security: [{}]` on anonymous endpoints. | `TUnit`, `Swashbuckle.AspNetCore.SwaggerGen` `10.1.7`, `Microsoft.OpenApi` `2.9.0` | **`SharedFoundation.ContractGate.Tests/OktaBearerOpenApiExtensionsTests.cs`** | Verifies OpenAPI contract generation in the isolated test project. |
| `Shared.Foundation.Tests/Shared.Foundation.Tests.csproj` (Modified) | References `Microsoft.EntityFrameworkCore.Sqlite` `10.0.7` and `TUnit` `*` (emits `NU1903` warning for transitive `SQLitePCLRaw.lib.e_sqlite3` `2.1.11`). | Added `Microsoft.AspNetCore.TestHost` `10.0.7` and pinned `SQLitePCLRaw.lib.e_sqlite3` `2.1.14` (fixes `GHSA-2m69-gcr7-jv3q`). | Test project only (not packed) | Applied in **`SharedFoundation.ContractGate.Tests.csproj`**. Documented separately as an optional test-only advisory fix for `Shared.Foundation.Tests.csproj` (not auto-merged). | `Shared.Foundation.Tests.csproj` remains untouched per strict production-isolation rules. |
| `README.md`, `Shared.Foundation/PROJECT_OVERVIEW.md`, `Shared.Foundation/RELEASE_NOTES_2.1.0.md`, `Shared.Foundation/USAGE_GUIDE.md` (Added/Modified) | Documented `Shared.Foundation` up to `2.0.5`/`2.0.6`. | Documented `2.1.0` changes in `Shared.Foundation` docs. | Markdown documentation | Documented in **`DEVELOPMENT_EXTENSION_ARCHITECTURE.md`**; original `Shared.Foundation` docs left untouched. | Keeps `Shared.Foundation` documentation aligned with `2.0.6`. |

---

## 3. Features Moved vs. Features Left in `Shared.Foundation`

### 3.1 Features Moved into `SharedFoundation.ContractGate`
1. **`TraceContextMiddleware` (`Shared.Foundation.Common.Middleware.TraceContextMiddleware`)**
   - Extracts W3C `traceparent` (`00-<32-hex-traceId>-<16-hex-spanId>-<2-hex-flags>`), rejecting malformed or all-zero trace IDs.
   - Assigns `HttpContext.TraceIdentifier` before downstream authentication and `GlobalExceptionMiddleware` execute.
   - Writes `X-Trace-Id` response header via `context.Response.OnStarting`.
   - Wraps the request in `_logger.BeginScope(new Dictionary<string, object?> { ["TraceId"] = context.TraceIdentifier })`.
   - Emits a single request completion log entry: `HTTP {Method} {Path} responded {StatusCode} in {ElapsedMs} ms trace_id={TraceId}` (`LogLevel.Error` for status `>= 500`, `LogLevel.Information` otherwise).
2. **`TraceContextExtensions` (`Shared.Foundation.Extensions.TraceContextExtensions`)**
   - `UseSharedFoundationTraceContext(this IApplicationBuilder app)`
   - `UseSharedFoundationTraceContext(this IApplicationBuilder app, IHostEnvironment environment)`
3. **`OktaBearerOpenApiExtensions` (`Shared.Foundation.Extensions.OktaBearerOpenApiExtensions`)**
   - `AddSharedFoundationOktaSecurity(this SwaggerGenOptions options)`
   - `AddSharedFoundationOktaSecurity(this SwaggerGenOptions options, IHostEnvironment environment, IConfiguration? configuration = null)`
   - `AnonymousOperationFilter` marking `[AllowAnonymous]` or unannotated endpoints with `security: [{}]`.
4. **Development Isolation & Configuration (`SharedFoundation.ContractGate.Configuration` / `SharedFoundation.ContractGate.Extensions`)**
   - `ContractGateOptions` (`SectionName = "ContractGate"`)
   - `ContractGateEnvironmentGuard` (fail-closed validation allowing only `Development` and `dev`)
   - `ContractGateServiceExtensions` (`AddSharedFoundationContractGate`, `UseSharedFoundationContractGate`)
5. **`NullableSchemaOpenApiExtensions` (`Shared.Foundation.Extensions.NullableSchemaOpenApiExtensions`), added in `2.0.8`**
   - `AddSharedFoundationNullableSchemas(this SwaggerGenOptions options)` turns on Swashbuckle's `SupportNonNullableReferenceTypes()` and `NonNullableReferenceTypesAsRequired()`; with Swashbuckle `10.1.7` the second also lists non-nullable value types (`int`, `decimal`, `bool`, `DateTime`, enums) in `required`.
   - Registers the internal `NullableReferencePropertySchemaFilter`, which rewrites only a nullable property whose schema is a `$ref` (`Child? OptionalChild`) as `allOf: [$ref]` with `nullable: true`, because OpenAPI 3.0 ignores `nullable` beside a bare `$ref`.
   - Deliberately has **no** environment guard and takes no `IHostEnvironment`: the services export their committed `contracts/openapi.json` with `dotnet swagger tofile` under `ASPNETCORE_ENVIRONMENT=Production`, and that export must be the strict document. It only shapes the generated schema and changes no runtime behaviour.
   - Covered by `NullableSchemaOpenApiExtensionsTests`, which generates a real document in a `Production` host.

### 3.2 Features Intentionally Left in `Shared.Foundation`
- All existing production abstractions and implementations in `Shared.Foundation` (`v2.0.6`) remain untouched:
  - `GlobalExceptionMiddleware` and `GlobalExceptionHandlingOptions` (already reads `HttpContext.TraceIdentifier` for the `traceId` property in error responses).
  - `ApplicationLogger<T>` (already reads `HttpContext.TraceIdentifier`).
  - `AddOktaAuthentication`, `AddOktaAuthorization`, and `AddOktaAuthenticationAndAuthorization`.
  - Repository Pattern, `UnitOfWork`, `NoOpUnitOfWork`, Raw SQL, MediatR pipeline behaviors (`LoggingBehavior`, `ValidationBehavior`, `CachingBehavior`, `IdempotencyBehavior`, `TransactionBehavior`), MassTransit / Azure Service Bus, Redis, SignalR, and Aspose.Cells licensing.

### 3.3 Candidate Shared Change Documented Separately (Not Auto-Merged)
- In `Shared.Foundation.Tests/Shared.Foundation.Tests.csproj`, `Microsoft.EntityFrameworkCore.Sqlite` `10.0.7` transitively resolves `SQLitePCLRaw.lib.e_sqlite3` `2.1.11`, which triggers NuGet warning `NU1903` (`GHSA-2m69-gcr7-jv3q`). Pinning `<PackageReference Include="SQLitePCLRaw.lib.e_sqlite3" Version="2.1.14" />` in `Shared.Foundation.Tests.csproj` resolves that test-only warning. Per the strict isolation constraints, `Shared.Foundation.Tests.csproj` was not modified in this branch; `SharedFoundation.ContractGate.Tests.csproj` includes the `2.1.14` pin and builds with `0` warnings.

---

## 4. Project Dependency Structure

```mermaid
graph LR
    DevTests[SharedFoundation.ContractGate.Tests] --> DevExt[SharedFoundation.ContractGate 2.0.8]
    DevExt --> SF[Shared.Foundation 2.0.7]
    DevExt --> Swashbuckle[Swashbuckle.AspNetCore.SwaggerGen 10.1.7]
    DevExt --> OpenApi[Microsoft.OpenApi 2.9.0]
    SFTests[Shared.Foundation.Tests] --> SF
```

- **Dependency Direction:** `SharedFoundation.ContractGate` -> `Shared.Foundation`
- `Shared.Foundation` has **zero** reference to `SharedFoundation.ContractGate`.
- `BuildingBlocks.sln` contains **only** `Shared.Foundation` and `Shared.Foundation.Tests`.
- `SharedFoundation.ContractGate.sln` contains `Shared.Foundation`, `SharedFoundation.ContractGate`, and `SharedFoundation.ContractGate.Tests`.
- When packed (`dotnet pack SharedFoundation.ContractGate/SharedFoundation.ContractGate.csproj`), the generated `.nuspec` declares:
  - `Shared.Foundation` `2.0.7`
  - `Swashbuckle.AspNetCore.SwaggerGen` `10.1.7`
  - `Microsoft.OpenApi` `2.9.0`

---

## 5. DI Registration, Configuration, and Environment Isolation Strategy

### 5.1 Configuration Options (`ContractGate`)
Optional configuration section in `appsettings.Development.json` or `appsettings.dev.json`:

```json
{
  "ContractGate": {
    "EnableTraceContext": true,
    "EnableOktaOpenApiSecurity": true
  }
}
```

If the `ContractGate` section is omitted, safe defaults (`EnableTraceContext = true`, `EnableOktaOpenApiSecurity = true`) are used when registered in `Development` / `dev`.

### 5.2 Runtime Fail-Closed Environment Guard
`ContractGateEnvironmentGuard` validates both `IHostEnvironment.EnvironmentName` and `IConfiguration["Environment"]`:
- **Allowed environments (case-insensitive):** `Development`, `dev`
- **Rejected environments (throws `InvalidOperationException`):** `QA`, `qa`, `UAT`, `uat`, `Production`, `prod`, `Staging`, empty/whitespace, or any unknown environment name.
- Even if `ASPNETCORE_ENVIRONMENT` is `Development`, if `IConfiguration["Environment"]` resolves to `qa`, `uat`, or `prod`, registration fails closed with `InvalidOperationException`.
- Existing Okta authentication (`AddOktaAuthenticationAndAuthorization`, `UseAuthentication()`, `UseAuthorization()`) is **never** bypassed or weakened.

---

## 6. Build, Packaging, and CI/CD Isolation

### 6.1 Solution & Pipeline Separation
1. **Production Pipeline (`Build/azure-devops/shared-foundation.yaml`, build definition `TAPS-BuildingBlocks`):**
   - Branch trigger: `dev`, `qa`, `uat`, `prod`. A fail-closed branch guard step stops the build on any other branch and on PR builds, so no artifact is generated from feature branches.
   - Path trigger: `Shared.Foundation/*`, `BuildingBlocks.sln`, `Build/azure-devops/shared-foundation.yaml`
   - Solution built: `BuildingBlocks.sln`
   - Project packed: `Shared.Foundation/Shared.Foundation.csproj`
   - Artifact: `drop` (`Shared.Foundation.2.0.7.nupkg` only)
   - Release: classic release `TAPS-Building-Block-Library - NonProd` (Dev/QA/UAT feeds) and `TAPS-Building-Block-Library - Prod`.
2. **ContractGate Pipeline (`Build/azure-devops/contract-gate.yaml`, build definition `TAPS-BuildingBlocks-ContractGate`):**
   - Branch trigger: `dev`, `qa`, `uat`, `prod`. A fail-closed branch guard step stops the build on any other branch and on PR builds, so no artifact is generated from feature branches.
   - Path trigger: `SharedFoundation.ContractGate/*`, `SharedFoundation.ContractGate.Tests/*`, `SharedFoundation.ContractGate.sln`, `Build/azure-devops/contract-gate.yaml`.
   - Builds `SharedFoundation.ContractGate.sln`, runs `SharedFoundation.ContractGate.Tests`, packs `SharedFoundation.ContractGate.csproj`, and publishes artifact `drop`.
   - Release: classic release `TAPS-Building-Block-ContractGate - NonProd` (Dev/QA/UAT feeds, triggered by `dev`/`qa`/`uat` builds) and `TAPS-Building-Block-ContractGate - Prod` (Prod feed, triggered by `prod` builds), mirroring Shared.Foundation.
   - Runtime isolation is unchanged: the library's own Development-environment guards still apply in every environment it is deployed to.
3. **Artifact and release controls (both packages):**
   - Artifacts are generated only from `dev`, `qa`, `uat` and `prod`, never from feature branches or PR builds.
   - Every classic release stage first verifies the build artifact's source branch (`Push to Dev Feed` = `dev`, `Push to QA` = `qa`, `Push to UAT Feed` = `uat`, `Push to Prod Feed` = `prod`) and fails before `dotnet push` otherwise.
   - Merges into `dev` need an approval from someone other than the PR author, and the release creator cannot approve their own release.

### 6.2 Consumer Build-Time & Runtime Opt-In Pattern
To ensure `SharedFoundation.ContractGate` is excluded from `QA`, `UAT`, and `Production` build artifacts in consuming microservices:

1. **Conditional Package Reference and Compilation Symbol in the Consumer WebAPI `.csproj`:**
```xml
<PropertyGroup>
  <EnableContractGate Condition="'$(EnableContractGate)' == ''">false</EnableContractGate>
  <DefineConstants Condition="'$(EnableContractGate)' == 'true'">$(DefineConstants);TAPS_CONTRACT_GATE</DefineConstants>
</PropertyGroup>

<ItemGroup Condition="'$(EnableContractGate)' == 'true'">
  <PackageReference Include="SharedFoundation.ContractGate" Version="2.0.7" />
</ItemGroup>
```

2. **Conditional Registration in Consumer `Program.cs` / Pipeline Extensions:**
```csharp
#if TAPS_CONTRACT_GATE
if (ContractGateEnvironmentGuard.IsDevelopmentEnvironment(builder.Environment, builder.Configuration))
{
    builder.Services.AddSharedFoundationContractGate(builder.Configuration, builder.Environment);
}
#endif
```
and at the start of the middleware pipeline (before `app.UseSharedFoundationExceptionHandling()`):
```csharp
#if TAPS_CONTRACT_GATE
if (ContractGateEnvironmentGuard.IsDevelopmentEnvironment(app.Environment, app.Configuration))
{
    app.UseSharedFoundationContractGate(app.Environment);
}
#endif
app.UseSharedFoundationExceptionHandling();
```

When `EnableContractGate` is `false` (the default for `QA`, `UAT`, `Production`, and standard `dotnet publish` container builds), the `SharedFoundation.ContractGate` package is not restored, compiled, copied to `/app/publish`, or listed in `.deps.json`.

---

## 7. Consuming Microservices Assessment

| Microservice | Current `Shared.Foundation` Version | Current `Swashbuckle.AspNetCore` Version | Needs PR 63554 Functionality? | Integration Notes |
|---|---|---|---|---|
| **TAPS.Assumptions** | `2.0.4` | `10.1.7` (`Microsoft.OpenApi` `2.9.0`) | Yes (adopted in PR 59937 on `contract-gate/adoption`) | Already uses Swashbuckle `10.1.7`. Can reference `SharedFoundation.ContractGate` `2.0.7` in `Src/Backend/TAPS.Assumptions/WebAPI/Taps.Assumptions.Api.csproj` behind `EnableContractGate` and expose `TraceContextMiddleware.TraceIdHeader` in CORS. |
| **TAPS.PricingAnalysis** | `2.0.4` | `10.1.7` (`Microsoft.OpenApi` `2.9.0`) | Yes (adopted in PR 59938 on `contract-gate/adoption`) | Already uses Swashbuckle `10.1.7`. Can reference `SharedFoundation.ContractGate` `2.0.7` in `Src/Backend/TAPS.PricingAnalysis/WebAPI/Taps.PricingAnalysis.Api.csproj` behind `EnableContractGate`. |
| **TAPS.Pricing** | `2.0.4` | `8.0.0` on `dev` (`10.1.7` on `contract-gate/adoption` branch) | Yes, when on Swashbuckle `10.1.7` | Because `SharedFoundation.ContractGate` depends on `Swashbuckle.AspNetCore.SwaggerGen` `10.1.7` (`Microsoft.OpenApi` `2.9.0`), `TAPS.Pricing` must upgrade `Swashbuckle.AspNetCore` from `8.0.0` to `10.1.7` (as done in `contract-gate/adoption`) when opting into `SharedFoundation.ContractGate`. Keeping this in `SharedFoundation.ContractGate` protects `TAPS.Pricing` on `dev` from being forced to upgrade just to consume `Shared.Foundation`. |
| **TAPS.DependencyGraph** | `2.0.4` | `10.1.7` (`Microsoft.OpenApi` `2.9.0`) | Optional / Future | Compatible (`Swashbuckle.AspNetCore` `10.1.7`), but does not currently require PR 63554 changes. Do not add unless needed. |
| **TAPS.PricingCalculation** | `2.0.6` | `10.0.1` | No | Does not require PR 63554 changes. Leave unchanged. |

---

## 8. Testing and Verification Summary

1. **`BuildingBlocks.sln` (Production Solution):**
   - `dotnet build BuildingBlocks.sln -c Release`: Succeeded.
   - `dotnet run --project Shared.Foundation.Tests/Shared.Foundation.Tests.csproj -c Release --no-build`: **67 / 67 passed**.
2. **`SharedFoundation.ContractGate.sln` (Development Extension Solution):**
   - `dotnet build SharedFoundation.ContractGate.sln -c Release`: Succeeded with **0 warnings, 0 errors**.
   - `dotnet run --project SharedFoundation.ContractGate.Tests/SharedFoundation.ContractGate.Tests.csproj -c Release --no-build`: **38 / 38 passed** (as of `2.0.8`).
   - Test coverage includes:
     - All PR 63554 `TraceContextMiddlewareTests` (completion log line, `TraceId` scope, 500 `Error` log level, pipeline integration with `GlobalExceptionMiddleware`, valid lower/uppercase W3C `traceparent`, and fallback on missing/malformed/wrong-version/all-zero/extra-segment `traceparent`).
     - All PR 63554 `OktaBearerOpenApiExtensionsTests` (root `Bearer` HTTP JWT security requirement and `security: [{}]` on `[AllowAnonymous]` and unannotated endpoints).
     - Environment isolation tests (`Development`, `development`, `dev`, `DEV` allowed; `QA`, `qa`, `UAT`, `uat`, `Production`, `prod`, `Staging`, whitespace, and unknown environments rejected with `InvalidOperationException`).
     - Negative tests for mismatched `IConfiguration["Environment"]` (`qa`, `uat`, `prod`), missing `ContractGate` configuration section, disabled feature flags, and verification that Okta authentication still returns `401 Unauthorized` on unauthenticated requests to `[Authorize]` endpoints.
3. **Package Isolation Verification:**
   - `Shared.Foundation.2.0.7.nupkg` contains only `lib/net10.0/Shared.Foundation.dll` and `LICENSE.txt` with zero reference to `SharedFoundation.ContractGate` or `Swashbuckle.AspNetCore.SwaggerGen`.
   - `SharedFoundation.ContractGate.2.0.7.nupkg` contains `lib/net10.0/SharedFoundation.ContractGate.dll` and declares dependencies on `Shared.Foundation` (`2.0.7`), `Microsoft.OpenApi` (`2.9.0`), and `Swashbuckle.AspNetCore.SwaggerGen` (`10.1.7`).

---

## 9. Known Limitations and Future Maintenance Guidance

- **Swashbuckle 10 Requirement for Consumers of the Extension:** `OktaBearerOpenApiExtensions` uses `Microsoft.OpenApi` `2.9.0` (`OpenApiSecuritySchemeReference`) and `Swashbuckle.AspNetCore.SwaggerGen` `10.1.7`. Any microservice opting into `SharedFoundation.ContractGate` must use `Swashbuckle.AspNetCore` `10.x`.
- **DevOps Pipeline Registration:** `Build/azure-devops/contract-gate.yaml` is registered as build definition `TAPS-BuildingBlocks-ContractGate`; its classic releases `TAPS-Building-Block-ContractGate - NonProd` and `- Prod` push to `TAPS-NUGET-DEV`, `TAPS-NUGET-QA`, `TAPS-NUGET-UAT` and `TAPS-NUGET-PROD` with the same stage approvals as Shared.Foundation.
- **Future Graduation to Production:** If a specific capability in `SharedFoundation.ContractGate` is later approved for all environments (`QA`, `UAT`, `Production`), move that type into `Shared.Foundation`, keep a `[TypeForwardedTo]` or deprecation shim in `SharedFoundation.ContractGate` for one development cycle, and bump `Shared.Foundation` minor version accordingly.
