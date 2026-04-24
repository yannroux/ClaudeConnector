# Implementation Plan: [FEATURE]

**Branch**: `[###-feature-name]` | **Date**: [DATE] | **Spec**: [link]
**Input**: Feature specification from `/specs/[###-feature-name]/spec.md`

**Note**: This template is filled in by the `/speckit.plan` command. See `.specify/templates/plan-template.md` for the execution workflow.

## Summary

[Extract from feature spec: primary requirement + technical approach from research]

## Technical Context

<!--
  ACTION REQUIRED: Replace the content in this section with the technical details
  for the project. The structure here is presented in advisory capacity to guide
  the iteration process.
-->

**Language/Version**: [e.g., C# 12 / .NET 8 LTS or NEEDS CLARIFICATION]  
**Primary Dependencies**: [e.g., ASP.NET Core, MCP SDK, Azure.Identity, OpenTelemetry or NEEDS CLARIFICATION]  
**Storage**: [if applicable, e.g., Azure SQL, PostgreSQL, Cosmos DB, Redis or N/A]  
**Testing**: [e.g., xUnit, FluentAssertions, Testcontainers, performance test tooling or NEEDS CLARIFICATION]  
**Target Platform**: [e.g., Linux containers on Azure Kubernetes Service or NEEDS CLARIFICATION]
**Project Type**: [e.g., C# MCP service using clean architecture or NEEDS CLARIFICATION]  
**Identity / Tenant Context**: [e.g., platform-issued JWT with companyId and userId claims or NEEDS CLARIFICATION]  
**Performance Goals**: [domain-specific, e.g., p95 latency, throughput, cold start, memory budget or NEEDS CLARIFICATION]  
**Constraints**: [domain-specific, e.g., <200ms p95, stateless container, tenant isolation, secrets externalized, UX consistency rules or NEEDS CLARIFICATION]  
**Scale/Scope**: [domain-specific, e.g., 10k users, 1M LOC, 50 screens or NEEDS CLARIFICATION]

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- [ ] Code quality approach preserves clean architecture boundaries, explicit contracts, null safety, and analyzer enforcement.
- [ ] Test strategy covers fail-first unit, contract, integration, and regression coverage where applicable.
- [ ] User experience consistency is defined for tool naming, parameters, responses, validation, and error handling.
- [ ] Performance budgets are explicit, measurable, and include a validation approach for affected paths.
- [ ] Tenant context is derived only from trusted JWT claims (`companyId`, `userId`) and enforced end-to-end.
- [ ] Delivery design includes Docker image creation, AKS deployment expectations, telemetry, health probes, timeouts, and graceful shutdown.

## Project Structure

### Documentation (this feature)

```text
specs/[###-feature]/
├── plan.md              # This file (/speckit.plan command output)
├── research.md          # Phase 0 output (/speckit.plan command)
├── data-model.md        # Phase 1 output (/speckit.plan command)
├── quickstart.md        # Phase 1 output (/speckit.plan command)
├── contracts/           # Phase 1 output (/speckit.plan command)
└── tasks.md             # Phase 2 output (/speckit.tasks command - NOT created by /speckit.plan)
```

### Source Code (repository root)
<!--
  ACTION REQUIRED: Replace the placeholder tree below with the concrete layout
  for this feature. Delete unused options and expand the chosen structure with
  real paths (e.g., apps/admin, packages/something). The delivered plan must
  not include Option labels.
-->

```text
src/
├── Domain/
├── Application/
├── Infrastructure/
└── Host/

tests/
├── Domain.UnitTests/
├── Application.UnitTests/
├── ContractTests/
└── IntegrationTests/

deploy/
├── docker/
└── kubernetes/
```

**Structure Decision**: [Document the selected structure, confirm inward dependency flow, and
reference the real directories captured above]

## Complexity Tracking

> **Fill ONLY if Constitution Check has violations that must be justified**

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| [e.g., 4th project] | [current need] | [why 3 projects insufficient] |
| [e.g., Repository pattern] | [specific problem] | [why direct DB access insufficient] |
