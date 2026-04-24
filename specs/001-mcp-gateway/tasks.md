# Tasks: Initial Production MCP Gateway

**Input**: Design documents from `/home/yannr/repos/hra/hackathon/claud4data/specs/001-mcp-gateway/`  
**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/`, `quickstart.md`, `.specify/memory/constitution.md`

**Tests**: Unit, contract, integration, and performance tests are REQUIRED for this feature.

**Organization**: Tasks are grouped by user story to enable independent implementation and testing of each story.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel
- **[Story]**: User story label (`[US1]`, `[US2]`, `[US3]`)
- Every task includes exact file paths

## Path Conventions

- **Solution**: `ClaudeConnector.McpGateway.sln`, `global.json`, `Directory.Build.props`, `Directory.Packages.props`
- **Source**: `src/ClaudeConnector.McpGateway.Domain/`, `src/ClaudeConnector.McpGateway.Application/`, `src/ClaudeConnector.McpGateway.Infrastructure/`, `src/ClaudeConnector.McpGateway.Host/`
- **Tests**: `tests/ClaudeConnector.McpGateway.Domain.UnitTests/`, `tests/ClaudeConnector.McpGateway.Application.UnitTests/`, `tests/ClaudeConnector.McpGateway.ContractTests/`, `tests/ClaudeConnector.McpGateway.IntegrationTests/`, `tests/ClaudeConnector.McpGateway.PerformanceTests/`
- **Deployment**: `deploy/docker/`, `deploy/aks/base/`, `deploy/aks/overlays/`

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Initialize the Clean Architecture solution, test projects, and baseline repo configuration.

- [X] T001 Create `ClaudeConnector.McpGateway.sln` and project files `src/ClaudeConnector.McpGateway.Domain/ClaudeConnector.McpGateway.Domain.csproj`, `src/ClaudeConnector.McpGateway.Application/ClaudeConnector.McpGateway.Application.csproj`, `src/ClaudeConnector.McpGateway.Infrastructure/ClaudeConnector.McpGateway.Infrastructure.csproj`, and `src/ClaudeConnector.McpGateway.Host/ClaudeConnector.McpGateway.Host.csproj`
- [X] T002 [P] Configure SDK, analyzers, nullable reference types, and package centralization in `global.json`, `Directory.Build.props`, `Directory.Packages.props`, and `.editorconfig`
- [X] T003 [P] Create test project files `tests/ClaudeConnector.McpGateway.Domain.UnitTests/ClaudeConnector.McpGateway.Domain.UnitTests.csproj`, `tests/ClaudeConnector.McpGateway.Application.UnitTests/ClaudeConnector.McpGateway.Application.UnitTests.csproj`, `tests/ClaudeConnector.McpGateway.ContractTests/ClaudeConnector.McpGateway.ContractTests.csproj`, `tests/ClaudeConnector.McpGateway.IntegrationTests/ClaudeConnector.McpGateway.IntegrationTests.csproj`, and `tests/ClaudeConnector.McpGateway.PerformanceTests/ClaudeConnector.McpGateway.PerformanceTests.csproj`
- [X] T004 [P] Add repository baseline files `.gitignore`, `nuget.config`, `src/ClaudeConnector.McpGateway.Host/appsettings.json`, and `src/ClaudeConnector.McpGateway.Host/appsettings.Development.json`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Build the shared tenant-safe, testable core required before any user story work starts.

**⚠️ CRITICAL**: No user story work starts before this phase is complete.

- [X] T005 Create shared domain primitives in `src/ClaudeConnector.McpGateway.Domain/Tenancy/TenantContext.cs`, `src/ClaudeConnector.McpGateway.Domain/Capabilities/CapabilityDescriptor.cs`, `src/ClaudeConnector.McpGateway.Domain/Operations/HealthSnapshot.cs`, and `src/ClaudeConnector.McpGateway.Domain/Errors/GatewayErrorCode.cs`
- [X] T006 [P] Define application ports in `src/ClaudeConnector.McpGateway.Application/Abstractions/Security/ICanonicalTokenValidator.cs`, `src/ClaudeConnector.McpGateway.Application/Abstractions/Platform/ITenantConfigurationReader.cs`, `src/ClaudeConnector.McpGateway.Application/Abstractions/Platform/IEntitlementReader.cs`, `src/ClaudeConnector.McpGateway.Application/Abstractions/Auditing/IAuditSink.cs`, and `src/ClaudeConnector.McpGateway.Application/Abstractions/Throttling/ITenantRateLimiter.cs`
- [X] T007 [P] Define shared request and result contracts in `src/ClaudeConnector.McpGateway.Application/Sessions/EstablishSession/EstablishSessionRequest.cs`, `src/ClaudeConnector.McpGateway.Application/Capabilities/DiscoverCapabilities/DiscoverCapabilitiesQuery.cs`, `src/ClaudeConnector.McpGateway.Application/Capabilities/InvokeCapability/InvokeCapabilityCommand.cs`, and `src/ClaudeConnector.McpGateway.Application/Common/Results/OperationResult.cs`
- [X] T008 Configure composition root and options binding in `src/ClaudeConnector.McpGateway.Host/Program.cs`, `src/ClaudeConnector.McpGateway.Host/Configuration/AuthenticationOptions.cs`, `src/ClaudeConnector.McpGateway.Host/Configuration/PlatformDependencyOptions.cs`, and `src/ClaudeConnector.McpGateway.Host/Configuration/GatewayOptions.cs`
- [X] T009 [P] Implement shared correlation and connector-safe error infrastructure in `src/ClaudeConnector.McpGateway.Host/Observability/CorrelationMiddleware.cs`, `src/ClaudeConnector.McpGateway.Host/Mcp/Protocol/McpErrorCatalog.cs`, and `src/ClaudeConnector.McpGateway.Host/Mcp/Protocol/McpProblemDetailsFactory.cs`
- [X] T010 [P] Register Azure Identity, Key Vault, HTTP clients, Polly, and Redis infrastructure in `src/ClaudeConnector.McpGateway.Infrastructure/DependencyInjection/ServiceCollectionExtensions.cs`
- [X] T011 [P] Create shared test harnesses in `tests/ClaudeConnector.McpGateway.IntegrationTests/Support/CustomWebApplicationFactory.cs`, `tests/ClaudeConnector.McpGateway.IntegrationTests/Support/FakePlatformServices.cs`, and `tests/ClaudeConnector.McpGateway.ContractTests/Support/ContractTestHost.cs`
- [X] T012 [P] Create the performance test bootstrap in `tests/ClaudeConnector.McpGateway.PerformanceTests/ScenarioBootstrap.cs`

**Checkpoint**: Foundation ready for independent user story implementation.

---

## Phase 3: User Story 1 - Secure Remote Tenant Access (Priority: P1) 🎯 MVP

**Goal**: Let an authenticated end user connect a remote MCP client that follows the published gateway/authentication contract, discover tenant-authorized capabilities with explicit zero-capability reasons when applicable, and invoke tenant-safe product functionality.

**Independent Test**: Connect with a valid canonical JWT from a remote client that follows the published gateway contract, verify discovery returns only tenant-authorized capabilities, confirm zero-capability discovery stays successful with `emptyReason` metadata set to `no_entitlement` or `no_configured_capabilities`, confirm non-conformant `initialize` or protocol-shape requests yield connector-safe failures, invoke an approved capability, and verify invalid or ambiguous tenant claims are denied without data leakage.

### Tests for User Story 1 ⚠️

- [X] T013 [P] [US1] Add fail-closed token and tenant-context unit tests in `tests/ClaudeConnector.McpGateway.Domain.UnitTests/Security/CanonicalAccessTokenTests.cs` and `tests/ClaudeConnector.McpGateway.Domain.UnitTests/Tenancy/TenantContextTests.cs`
- [X] T014 [P] [US1] Add session establishment and entitlement-filtering unit tests in `tests/ClaudeConnector.McpGateway.Application.UnitTests/Sessions/EstablishSessionHandlerTests.cs` and `tests/ClaudeConnector.McpGateway.Application.UnitTests/Capabilities/DiscoverCapabilitiesHandlerTests.cs`
- [X] T015 [P] [US1] Add MCP contract tests for canonical authentication, tenant-filtered discovery, explicit zero-capability `emptyReason` metadata (`no_entitlement` vs `no_configured_capabilities`), unsupported-client/non-conformant `initialize` and protocol-shape failures, invocation, and stable error categories in `tests/ClaudeConnector.McpGateway.ContractTests/Mcp/McpGatewayContractTests.cs`
- [X] T016 [P] [US1] Add integration tests for valid token, invalid token, suspended tenant, zero-capability discovery reasons, and tenant-safe invocation in `tests/ClaudeConnector.McpGateway.IntegrationTests/McpGateway/SecureRemoteTenantAccessTests.cs`
- [X] T017 [P] [US1] Add connection, discovery, and short-invocation performance scenarios in `tests/ClaudeConnector.McpGateway.PerformanceTests/Scenarios/SecureRemoteTenantAccessScenarios.cs`

### Implementation for User Story 1

- [X] T018 [P] [US1] Implement `src/ClaudeConnector.McpGateway.Domain/Security/CanonicalAccessToken.cs`, `src/ClaudeConnector.McpGateway.Domain/Identity/UserIdentity.cs`, `src/ClaudeConnector.McpGateway.Domain/Sessions/McpSession.cs`, and `src/ClaudeConnector.McpGateway.Domain/Capabilities/CapabilityInvocation.cs`
- [X] T019 [P] [US1] Implement the session-establishment use case in `src/ClaudeConnector.McpGateway.Application/Sessions/EstablishSession/EstablishSessionHandler.cs` and `src/ClaudeConnector.McpGateway.Application/Sessions/EstablishSession/EstablishSessionResult.cs`
- [X] T020 [P] [US1] Implement the capability-discovery use case with successful empty discovery envelopes and explicit `emptyReason` metadata in `src/ClaudeConnector.McpGateway.Application/Capabilities/DiscoverCapabilities/DiscoverCapabilitiesHandler.cs` and `src/ClaudeConnector.McpGateway.Application/Capabilities/DiscoverCapabilities/CapabilityDiscoveryResult.cs`
- [X] T021 [P] [US1] Implement the capability-invocation use case in `src/ClaudeConnector.McpGateway.Application/Capabilities/InvokeCapability/InvokeCapabilityHandler.cs` and `src/ClaudeConnector.McpGateway.Application/Capabilities/InvokeCapability/InvocationResult.cs`
- [X] T022 [US1] Implement canonical JWT validation and claim extraction in `src/ClaudeConnector.McpGateway.Infrastructure/Authentication/JwtCanonicalTokenValidator.cs`
- [X] T023 [US1] Implement platform tenant, entitlement, and audit adapters in `src/ClaudeConnector.McpGateway.Infrastructure/Platform/TenantConfigurationClient.cs`, `src/ClaudeConnector.McpGateway.Infrastructure/Platform/EntitlementsClient.cs`, and `src/ClaudeConnector.McpGateway.Infrastructure/Auditing/OpenTelemetryAuditSink.cs`
- [X] T024 [US1] Implement tenant-aware rate and concurrency controls in `src/ClaudeConnector.McpGateway.Infrastructure/Throttling/InMemoryTenantRateLimiter.cs`
- [X] T025 [US1] Implement the stateless streamable HTTP MCP surface with official SDK registration, tenant-filtered discovery, and attributed tool execution in `src/ClaudeConnector.McpGateway.Host/Program.cs`, `src/ClaudeConnector.McpGateway.Host/Mcp/Protocol/McpGatewaySessionMiddleware.cs`, `src/ClaudeConnector.McpGateway.Host/Mcp/Protocol/McpGatewayProtocolHandlers.cs`, `src/ClaudeConnector.McpGateway.Host/Mcp/Protocol/McpGatewayToolSupport.cs`, and `src/ClaudeConnector.McpGateway.Host/Mcp/ToolTypes/TenantGatewayToolType.cs`

**Checkpoint**: User Story 1 is independently functional and deployable as the MVP.

---

## Phase 4: User Story 2 - Flexible Customer Identity Federation (Priority: P2)

**Goal**: Support both SaaS-managed and federated tenant identity modes while preserving one canonical JWT contract at the MCP gateway and keeping already-issued canonical sessions outside the live upstream customer-managed IdP dependency boundary.

**Independent Test**: Configure one SaaS-managed tenant and one federated tenant, validate both issue the same canonical claims into the gateway, simulate an upstream customer-managed IdP outage after canonical token issuance to confirm existing sessions continue until token expiry or invalidation while new sign-ins/token issuance fail upstream, and confirm misconfigured federation trust still fails closed.

### Tests for User Story 2 ⚠️

- [X] T026 [P] [US2] Add tenant identity mode and trust-state unit tests in `tests/ClaudeConnector.McpGateway.Domain.UnitTests/Identity/TenantIdentityConfigurationTests.cs`
- [X] T027 [P] [US2] Add application tests for auth-mode parity and trust-status denial in `tests/ClaudeConnector.McpGateway.Application.UnitTests/Identity/EvaluateTenantIdentityConfigurationHandlerTests.cs`
- [X] T028 [P] [US2] Add contract tests for identical MCP behavior across SaaS-managed and federated canonical tokens plus existing-session continuity during upstream IdP outage in `tests/ClaudeConnector.McpGateway.ContractTests/Mcp/FlexibleIdentityFederationContractTests.cs`
- [X] T029 [P] [US2] Add integration tests for SaaS-managed tenants, federated tenants, established canonical-session continuity during upstream IdP outage, and misconfigured federation denial in `tests/ClaudeConnector.McpGateway.IntegrationTests/Identity/FlexibleIdentityFederationTests.cs`
- [X] T030 [P] [US2] Add mixed-auth-mode performance regression scenarios in `tests/ClaudeConnector.McpGateway.PerformanceTests/Scenarios/FlexibleIdentityFederationScenarios.cs`

### Implementation for User Story 2

- [X] T031 [P] [US2] Implement `src/ClaudeConnector.McpGateway.Domain/Identity/TenantIdentityConfiguration.cs` and `src/ClaudeConnector.McpGateway.Domain/Identity/TrustStatus.cs`
- [X] T032 [P] [US2] Implement tenant identity evaluation logic that enforces trust status for new canonical access decisions while preserving the canonical-token trust boundary and avoiding live IdP dependency for already-issued sessions in `src/ClaudeConnector.McpGateway.Application/Identity/EvaluateTenantIdentityConfiguration/EvaluateTenantIdentityConfigurationHandler.cs` and `src/ClaudeConnector.McpGateway.Application/Identity/EvaluateTenantIdentityConfiguration/TenantIdentityEvaluationResult.cs`
- [X] T033 [US2] Implement tenant identity configuration retrieval and caching in `src/ClaudeConnector.McpGateway.Infrastructure/Platform/TenantIdentityConfigurationClient.cs` and `src/ClaudeConnector.McpGateway.Infrastructure/Caching/TenantIdentityConfigurationCache.cs`
- [X] T034 [US2] Implement host-side auth-mode parity and federation-safe error handling that preserves canonical-token trust semantics without live upstream IdP rechecks for existing sessions in `src/ClaudeConnector.McpGateway.Host/Authentication/CanonicalTokenEvents.cs` and `src/ClaudeConnector.McpGateway.Host/Mcp/Protocol/McpErrorCatalog.cs`
- [X] T035 [US2] Implement auth-mode-aware audit enrichment in `src/ClaudeConnector.McpGateway.Infrastructure/Auditing/AuditEventFactory.cs` and `src/ClaudeConnector.McpGateway.Host/Observability/TelemetryTags.cs`

**Checkpoint**: User Story 2 works without breaking User Story 1 and proves canonical-token parity across auth modes.

---

## Phase 5: User Story 3 - Operable Production Service (Priority: P3)

**Goal**: Make the gateway production-ready for AKS with health probes, secure configuration, structured telemetry, resilience, and repeatable container delivery.

**Independent Test**: Deploy the containerized service, verify startup/liveness/readiness probes, confirm secure config loading and graceful shutdown, inject dependency failures, and observe actionable telemetry.

### Tests for User Story 3 ⚠️

- [X] T036 [P] [US3] Add readiness and graceful-shutdown unit tests in `tests/ClaudeConnector.McpGateway.Application.UnitTests/Operations/HealthSnapshotServiceTests.cs`
- [X] T037 [P] [US3] Add contract tests for `GET /health/live`, `GET /health/ready`, and `GET /health/startup` in `tests/ClaudeConnector.McpGateway.ContractTests/Runtime/HealthRuntimeContractTests.cs`
- [X] T038 [P] [US3] Add integration tests for secure config loading, dependency outage fail-closed behavior, and SIGTERM drain in `tests/ClaudeConnector.McpGateway.IntegrationTests/Runtime/OperationalReadinessTests.cs`
- [X] T039 [P] [US3] Add startup-to-ready, degraded-service, and sustained-availability evidence scenarios for SC-002 and SC-003 in `tests/ClaudeConnector.McpGateway.PerformanceTests/Scenarios/OperationalReadinessScenarios.cs`

### Implementation for User Story 3

- [X] T040 [P] [US3] Implement readiness evaluation in `src/ClaudeConnector.McpGateway.Application/Operations/HealthSnapshotService.cs` and `src/ClaudeConnector.McpGateway.Application/Operations/DependencyReadinessEvaluator.cs`
- [X] T041 [P] [US3] Implement host probe endpoints and graceful shutdown coordination in `src/ClaudeConnector.McpGateway.Host/Endpoints/HealthEndpoints.cs`, `src/ClaudeConnector.McpGateway.Host/Runtime/GracefulShutdownService.cs`, and `src/ClaudeConnector.McpGateway.Host/Program.cs`
- [X] T042 [P] [US3] Implement OpenTelemetry exporters, redaction, and incident-triage correlation fields needed to identify tenant, user, request path, and failure category for SC-005 in `src/ClaudeConnector.McpGateway.Infrastructure/Telemetry/OpenTelemetrySetup.cs`, `src/ClaudeConnector.McpGateway.Infrastructure/Telemetry/TelemetryRedactionProcessor.cs`, and `src/ClaudeConnector.McpGateway.Host/Observability/TelemetryTags.cs`
- [X] T043 [P] [US3] Implement dependency health checks and resilience policies in `src/ClaudeConnector.McpGateway.Infrastructure/Health/TokenMetadataHealthCheck.cs`, `src/ClaudeConnector.McpGateway.Infrastructure/Health/PlatformDependencyHealthCheck.cs`, and `src/ClaudeConnector.McpGateway.Infrastructure/Resilience/HttpPolicyRegistry.cs`
- [X] T044 [US3] Create the production container image definition in `deploy/docker/Dockerfile`
- [X] T045 [US3] Create AKS base manifests in `deploy/aks/base/deployment.yaml`, `deploy/aks/base/service.yaml`, and `deploy/aks/base/kustomization.yaml`
- [X] T046 [US3] Create AKS overlays and the CI release gate workflow in `deploy/aks/overlays/dev/kustomization.yaml`, `deploy/aks/overlays/prod/kustomization.yaml`, and `.github/workflows/mcp-gateway-ci.yml`

**Checkpoint**: User Story 3 provides an independently operable production deployment surface.

---

## Phase 6: Polish & Cross-Cutting Concerns

**Purpose**: Final consistency, architecture enforcement, and release readiness across all stories.

- [X] T047 [P] Update developer and operator guidance for contract-conformant remote clients, approved pilot connector validation scope, zero-capability discovery reasons, explicit SC-001 first-success/operator-free walkthrough expectations, MVP retry/idempotency deferral for timeout/interruption on current read-oriented capabilities, and AKS deployment flow in `README.md` and `specs/001-mcp-gateway/quickstart.md`
- [X] T048 [P] Add clean-architecture dependency tests in `tests/ClaudeConnector.McpGateway.Application.UnitTests/Architecture/CleanArchitectureDependencyTests.cs`
- [X] T049 Normalize connector-safe wording, explicit empty-discovery explanations, and telemetry-safe identifiers in `src/ClaudeConnector.McpGateway.Host/Mcp/Protocol/McpErrorCatalog.cs`, `src/ClaudeConnector.McpGateway.Host/Mcp/Protocol/McpGatewayProtocolHandlers.cs`, `src/ClaudeConnector.McpGateway.Infrastructure/Telemetry/TelemetryRedactionProcessor.cs`, and `tests/ClaudeConnector.McpGateway.ContractTests/Mcp/McpGatewayContractTests.cs`
- [X] T050 Validate approved pilot connector release-gate artifacts plus explicit SC-001 first-success/operator-free walkthrough evidence, explicit SC-003 and SC-005 evidence, and documented MVP retry/idempotency expectations in `specs/001-mcp-gateway/plan.md`, `specs/001-mcp-gateway/quickstart.md`, `deploy/debug/remote-mcp-debug.sh`, `tests/ClaudeConnector.McpGateway.PerformanceTests/Scenarios/OperationalReadinessScenarios.cs`, `tests/ClaudeConnector.McpGateway.IntegrationTests/Runtime/OperationalReadinessTests.cs`, and `.github/workflows/mcp-gateway-ci.yml`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Phase 1: Setup** → no dependencies
- **Phase 2: Foundational** → depends on Phase 1
- **Phase 3: US1** → depends on Phase 2
- **Phase 4: US2** → depends on Phase 2 and builds on the canonical gateway flow delivered in US1
- **Phase 5: US3** → depends on Phase 2 and should start after the US1 host surface exists
- **Phase 6: Polish** → depends on all selected user stories being complete

### User Story Dependency Graph

- **US1 (P1)** → first deliverable / MVP
- **US2 (P2)** → extends US1 with SaaS-managed vs federated identity parity
- **US3 (P3)** → can proceed alongside late US2 work once US1 host/runtime baseline exists

### Within Each User Story

- Tests fail first before implementation
- Domain before application
- Application before infrastructure and host adapters
- Core host/runtime behavior before deployment packaging
- Story must pass its own independent test before moving on

### Parallel Opportunities

- Setup: `T002-T004`
- Foundational: `T006-T012` except `T008`
- US1: `T013-T017`, `T018-T021`
- US2: `T026-T032`
- US3: `T036-T043`
- Polish: `T047-T048`

---

## Parallel Example: User Story 1

```bash
# Run fail-first tests in parallel
T013  T014  T015  T016  T017

# Build independent domain/application slices in parallel
T018  T019  T020  T021
```

## Parallel Example: User Story 2

```bash
# Run identity-mode tests in parallel
T026  T027  T028  T029  T030

# Build domain/application identity parity logic in parallel
T031  T032
```

## Parallel Example: User Story 3

```bash
# Run operational tests in parallel
T036  T037  T038  T039

# Build runtime readiness, telemetry, and resilience in parallel
T040  T041  T042  T043
```

---

## Implementation Strategy

### MVP First

1. Complete Phase 1
2. Complete Phase 2
3. Complete Phase 3 (US1)
4. Validate the US1 independent test end-to-end
5. Demo/deploy the MVP gateway

### Incremental Delivery

1. Foundation complete
2. Deliver US1 secure remote tenant access
3. Add US2 identity federation parity
4. Add US3 AKS operational readiness
5. Finish polish and release gates

### Parallel Team Strategy

1. Team completes Setup + Foundational together
2. After US1 is underway:
   - Engineer A: US1 infrastructure/host
   - Engineer B: US2 identity-mode parity
   - Engineer C: US3 runtime/AKS readiness
3. Finish with shared polish and release validation
