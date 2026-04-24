# Implementation Plan: Initial Production MCP Gateway

**Branch**: `001-deliver-mcp-gateway` | **Date**: 2026-04-14 | **Spec**: `/home/yannr/repos/hra/hackathon/claud4data/specs/001-mcp-gateway/spec.md`
**Input**: Feature specification from `/home/yannr/repos/hra/hackathon/claud4data/specs/001-mcp-gateway/spec.md`

## Summary

Deliver the production MCP gateway as a stateless ASP.NET Core service on AKS using the official
`ModelContextProtocol.AspNetCore` transport and attributed tool types. Product-facing capabilities
are exposed as MCP tools from thin Host-layer adapters, while tenant resolution, entitlement
checks, audit logging, and business behavior stay in Application and Domain. Discovery remains
tenant-filtered, zero-capability discovery remains a successful response with explicit reason
metadata, contract-conformant remote clients are supported with formal first-release validation
focused on approved pilot connectors, and existing canonical sessions remain valid through upstream
IdP outages until token expiry or invalidation.

## Technical Context

**Language/Version**: C# 13 / .NET 10 LTS  
**Primary Dependencies**: ASP.NET Core, `ModelContextProtocol.AspNetCore`, `ModelContextProtocol` attributed tool APIs, JWT validation components, OpenTelemetry, Azure.Identity  
**Storage**: No feature-owned transactional store; upstream platform services remain authoritative; optional Redis only for shared throttling/coordination concerns  
**Testing**: xUnit, FluentAssertions, ASP.NET Core integration host tests, MCP contract tests, performance scenario tests  
**Target Platform**: Linux containers on Azure Kubernetes Service  
**Project Type**: Clean-architecture C# MCP gateway with public streamable HTTP transport  
**Identity / Tenant Context**: Platform-issued canonical JWT only; tenant/user context derived from trusted `companyId` and `userId` claims  
**Performance Goals**: p95 initialize/auth <= 2s, p95 discovery <= 1s, p95 short-running invocation <= 3s, ready after restart <= 60s; operational evidence must support SC-003 and SC-005  
**Constraints**: Stateless transport, attributed tool implementation, tenant-filtered discovery, successful zero-capability discovery with explicit `emptyReason` metadata, fail-closed authz, canonical session continuity across upstream IdP outages, MVP retry/idempotency limited to safe retries of the current read-oriented starter capabilities, Docker-first AKS delivery, externalized secrets, consistent connector-safe errors  
**Scale/Scope**: Initial production release for pilot tenants with starter capabilities (`tenant.echo`, `tenant.health`), support for remote clients that conform to the published gateway/auth contract, and formal validation focused on approved pilot connectors first

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- [x] Code quality approach preserves clean architecture boundaries, explicit contracts, null safety, and analyzer enforcement.
- [x] Test strategy covers fail-first unit, contract, integration, and regression coverage where applicable.
- [x] User experience consistency is defined for tool naming, parameters, responses, validation, and error handling.
- [x] Performance budgets are explicit, measurable, and include a validation approach for affected paths.
- [x] Tenant context is derived only from trusted JWT claims (`companyId`, `userId`) and enforced end-to-end.
- [x] Delivery design includes Docker image creation, AKS deployment expectations, telemetry, health probes, timeouts, and graceful shutdown.

**Post-design re-check**: Pass. The attributed tool model remains confined to Host, discovery stays
tenant-filtered and connector-safe, canonical JWT trust boundaries remain explicit, and the design
includes Docker-first AKS delivery plus telemetry/health evidence for SC-003 and SC-005.

## Project Structure

### Documentation (this feature)

```text
specs/001-mcp-gateway/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   ├── health-and-runtime.md
│   └── mcp-gateway.md
└── tasks.md
```

### Source Code (repository root)

```text
src/
├── ClaudeConnector.McpGateway.Domain/
├── ClaudeConnector.McpGateway.Application/
├── ClaudeConnector.McpGateway.Infrastructure/
└── ClaudeConnector.McpGateway.Host/
    ├── Mcp/
    │   ├── Protocol/
    │   └── ToolTypes/
    └── Observability/

tests/
├── ClaudeConnector.McpGateway.Domain.UnitTests/
├── ClaudeConnector.McpGateway.Application.UnitTests/
├── ClaudeConnector.McpGateway.ContractTests/
├── ClaudeConnector.McpGateway.IntegrationTests/
└── ClaudeConnector.McpGateway.PerformanceTests/

deploy/
├── docker/
└── aks/
    ├── base/
    └── overlays/
```

**Structure Decision**: Keep MCP SDK transport registration and attributed tool types in
`ClaudeConnector.McpGateway.Host`; keep entitlement, invocation, canonical-token trust, and tenant
lifecycle rules in Application/Domain; keep downstream platform integrations, telemetry exporters,
and token-validation plumbing in Infrastructure. Host adapters remain thin and all business rules
continue to flow inward across explicit contracts.

## Complexity Tracking

No constitutional exceptions required.
