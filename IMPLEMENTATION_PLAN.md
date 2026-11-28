# Implementation Plan: Development-Only Extension for Shared.Foundation (PR 63554)

## Overview

This plan tracks the extraction and implementation of the functionality introduced in Azure DevOps PR 63554 (`contract-gate/adoption` -> `dev`, merge commit `8b27f10`, head `b0ac70e`, base `de7e3f5`) into an isolated, development-only .NET 10 class library (`SharedFoundation.ContractGate`) within the `TAPS.BuildingBlocks` workspace, while leaving the production `Shared.Foundation` library (`v2.0.6`) completely unchanged.

---

## Slices

### Slice 1: Analyze Existing `Shared.Foundation` Baseline and Verify Build/Test Health
- **Status:** Completed
- **Scope:**
  - Review `BuildingBlocks.sln`, `Shared.Foundation/Shared.Foundation.csproj` (`net10.0`, `v2.0.6`), `Shared.Foundation.Tests/Shared.Foundation.Tests.csproj`, and `azure-pipelines.yaml`.
  - Verify public extension points (`GlobalExceptionMiddleware` reading `HttpContext.TraceIdentifier`, `ApplicationLogger<T>` reading `HttpContext.TraceIdentifier`, `AddOktaAuthenticationAndAuthorization` authorization policies, `SwaggerGenOptions`, and `IApplicationBuilder`).
  - Run baseline Release build and test suite (`67/67` passing tests).

### Slice 2: Complete File-by-File Analysis of PR 63554 and Consumer Usage
- **Status:** Completed
- **Scope:**
  - Fetch `refs/pull/63554/merge` (`8b27f104999fa82bf41810e7d6b4dde6638577f8`, merging `b0ac70e` into `de7e3f5`).
  - Inspect all 12 changed files in PR 63554 and cross-check related consumer contract-gate adoption changes (`TAPS.Assumptions`, `TAPS.PricingAnalysis`, `TAPS.Pricing`).
  - Build the complete change-impact matrix classifying what moves to `SharedFoundation.ContractGate`, what remains unchanged in `Shared.Foundation`, and what test-only advisory remediation is documented separately.

### Slice 3: Create Isolated Branch, Solution, and `SharedFoundation.ContractGate` Project
- **Status:** Completed
- **Scope:**
  - Create local branch `feature/development-only-shared-foundation-extension` from `dev` (`de7e3f5`).
  - Create `SharedFoundation.ContractGate.sln` (separate from `BuildingBlocks.sln` so production `BuildingBlocks.sln` never builds or packs the development extension).
  - Create `SharedFoundation.ContractGate/SharedFoundation.ContractGate.csproj` (`2.0.7`) targeting `net10.0`, referencing `Shared.Foundation` (`2.0.7`), `Swashbuckle.AspNetCore.SwaggerGen` `10.1.7`, and `Microsoft.OpenApi` `2.9.0`.

### Slice 4: Implement PR 63554 Functionality and Fail-Closed Development Isolation
- **Status:** Completed
- **Scope:**
  - Implement `TraceContextMiddleware` (`X-Trace-Id` header, W3C `traceparent` parsing, `TraceId` logger scope, completion log line matching OW calculation service format).
  - Implement `OktaBearerOpenApiExtensions.AddSharedFoundationOktaSecurity` (`Bearer` HTTP JWT security scheme, root security requirement, and `AnonymousOperationFilter` marking `[AllowAnonymous]` or unannotated endpoints with `security: [{}]`).
  - Implement `ContractGateOptions`, `ContractGateEnvironmentGuard`, and `ContractGateServiceExtensions` (`AddSharedFoundationContractGate`, `UseSharedFoundationContractGate`, `UseSharedFoundationTraceContext`) enforcing fail-closed execution limited strictly to `Development` / `dev` environments while preserving PR 63554 behavior.

### Slice 5: Create Automated Test Suite (`SharedFoundation.ContractGate.Tests`)
- **Status:** Completed
- **Scope:**
  - Create `SharedFoundation.ContractGate.Tests/SharedFoundation.ContractGate.Tests.csproj` using TUnit (`net10.0`), `Microsoft.AspNetCore.TestHost` `10.0.7`, and `SQLitePCLRaw.lib.e_sqlite3` `2.1.14`.
  - Port and expand `TraceContextMiddlewareTests` and `OktaBearerOpenApiExtensionsTests` from PR 63554.
  - Add environment-isolation, configuration-binding, negative-scenario (`QA`, `qa`, `UAT`, `uat`, `Production`, `prod`, `Staging`, empty/unknown environment, disabled options), and Okta authentication non-bypass verification tests (`37/37` passing).

### Slice 6: Consumer Microservice Opt-In Pattern and CI/CD Pipeline Isolation
- **Status:** Completed
- **Scope:**
  - Create isolated CI pipeline `Build/azure-devops/development-extension.yaml` triggered only on `dev` / `feature/*` for `SharedFoundation.ContractGate/*` while keeping `azure-pipelines.yaml` scoped strictly to `Shared.Foundation/*` and `BuildingBlocks.sln`.
  - Document consumer MSBuild opt-in isolation (`EnableContractGate`) and verify that Release pack outputs for `Shared.Foundation` (`2.0.6`) contain zero `SharedFoundation.ContractGate` binaries or dependency metadata.

### Slice 7: Full Verification and Architecture Documentation
- **Status:** Completed
- **Scope:**
  - Execute builds, packs, and test suites for both `BuildingBlocks.sln` (`67/67` passed) and `SharedFoundation.ContractGate.sln` (`37/37` passed, `0` warnings).
  - Verify zero diff on `Shared.Foundation/`, `Shared.Foundation.Tests/`, `BuildingBlocks.sln`, and `azure-pipelines.yaml`.
  - Author `DEVELOPMENT_EXTENSION_ARCHITECTURE.md` and finalize `IMPLEMENTATION_PLAN.md`.
