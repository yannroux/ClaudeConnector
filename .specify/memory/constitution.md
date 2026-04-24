<!--
Sync Impact Report
Version change: 1.0.0 -> 1.1.0
Modified principles:
- I. Clean Architecture Boundaries -> I. Code Quality Preserves Clean Architecture
- II. Azure-Native Container Delivery -> II. Testing Standards Are Release Gates
- III. Tenant-Safe Security and Isolation -> III. User Experience Consistency Across Interfaces
- IV. Testable Contracts and Quality Gates -> IV. Performance Budgets Are Non-Negotiable
- V. Operational Observability and Resilience -> V. Tenant-Safe Cloud Delivery
Added sections:
- None
Removed sections:
- None
Templates requiring updates:
- ✅ updated .specify/templates/plan-template.md
- ✅ updated .specify/templates/spec-template.md
- ✅ updated .specify/templates/tasks-template.md
- ✅ updated .github/copilot-instructions.md
- ✅ verified .specify/templates/commands/*.md (directory not present)
Follow-up TODOs:
- None
-->
# ClaudeConnector Constitution

## Core Principles

### I. Code Quality Preserves Clean Architecture
All production code MUST keep domain rules inside Domain and Application layers and MUST preserve
inward dependency flow from Host and Infrastructure. Changes MUST improve or maintain readability,
remove dead code in touched areas, avoid unnecessary duplication, and keep contracts explicit,
null-safe, and reviewable. Business logic MUST NOT be hidden in handlers, controllers, Azure SDK
wrappers, repositories, or deployment glue.

Rationale: Code quality is enforceable only when architecture boundaries stay clear and business
behavior remains easy to reason about, test, and change.

### II. Testing Standards Are Release Gates
Every change MUST include automated tests at the correct level: unit tests for domain and
application rules, contract tests for MCP-facing behavior, and integration tests for infrastructure,
authentication, and tenant-boundary flows. Tests for new behavior and bug fixes MUST fail before
implementation and pass before merge. `dotnet build`, `dotnet test`, and Docker image build
validation MUST succeed for every release candidate.

Rationale: Fail-first automated evidence is the fastest way to prove correctness in a multi-tenant
cloud service.

### III. User Experience Consistency Across Interfaces
All user-facing surfaces, including MCP tool names, parameter names, response shapes, validation
messages, status text, and error handling, MUST follow shared conventions and behave consistently
for equivalent actions. User-facing errors MUST be actionable, concise, and MUST NOT reveal tenant
data, secrets, or internal implementation details. Changes that affect interaction patterns MUST
document how they align with existing workflows or explicitly replace them.

Rationale: A developer-facing product still has a user experience, and consistency reduces mistakes,
support load, and adoption friction.

### IV. Performance Budgets Are Non-Negotiable
Each feature that affects a request, workflow, or background path MUST define measurable performance
budgets before implementation, including the relevant latency, throughput, startup, and resource-use
expectations. Designs and code MUST avoid known hot-path regressions such as unbounded scans,
synchronous blocking in asynchronous flows, excessive allocations, and repeated tenant lookups that
can be cached safely. A change that cannot meet its budget MUST document the exception, mitigation,
and approval before merge.

Rationale: Performance is part of functional correctness for a shared SaaS platform and directly
affects cost, scalability, and user trust.

### V. Tenant-Safe Cloud Delivery
The service MUST derive tenant context only from trusted authentication claims, including
`companyId` and `userId`, and MUST enforce that context through routing, authorization, data
access, caching, logging, and background processing. Route or payload values MAY assist resource
selection but MUST NOT override trusted tenant identity. Every deployable service MUST ship as a
Docker image, run as a stateless Linux workload on Azure Kubernetes Service, expose health signals,
honor cancellation and graceful shutdown, and emit structured telemetry safe for multi-tenant
operations.

Rationale: Secure tenant isolation and Docker-first AKS delivery are baseline product requirements,
not optional infrastructure preferences.

## Technology Standards

- Production code MUST be implemented in C# on a supported .NET LTS release.
- Nullable reference types, repository analyzers, and formatting rules MUST be enabled and treated
  as part of code quality enforcement unless a documented exception is approved.
- Source layout MUST make clean architecture boundaries obvious, typically through
  `src/Domain`, `src/Application`, `src/Infrastructure`, and `src/Host` or equivalent clearly
  named projects.
- Public contracts MUST use explicit request and response models, validation, and cancellation-aware
  asynchronous APIs where I/O is involved.
- Dockerfiles, Kubernetes manifests or Helm charts, and deployment automation MUST target AKS as
  the primary production environment.
- Configuration and secrets MUST come from environment-backed providers or managed services; repo
  committed secrets are prohibited.
- Telemetry MUST include correlation context required to diagnose tenant-safe behavior without
  exposing secrets, tokens, or cross-tenant data.

## Delivery Workflow

- Specifications MUST describe the intended user journey, UX consistency expectations, tenant and
  authentication assumptions, and measurable performance targets for affected paths.
- Implementation plans MUST pass a constitution check covering code quality boundaries, fail-first
  testing, UX consistency, performance validation, tenant isolation, and Docker-first AKS delivery.
- Task lists MUST include work for analyzers or refactoring, automated tests, UX consistency
  updates, performance validation, and operational readiness whenever those concerns are affected.
- Pull requests MUST identify architecture boundary impacts, test evidence, user-facing behavior
  changes, and performance budget changes or explicitly state that none apply.
- Exceptions to these rules MUST be documented in the relevant spec or plan with approval,
  mitigation, and a defined expiry or follow-up action.

## Governance

This constitution overrides conflicting local habits, prompts, and template defaults. Amendments
MUST update this file and every affected template or guidance file in the same change set.
Constitution versioning follows semantic versioning: MAJOR for incompatible removals or principle
redefinitions, MINOR for new principles or materially expanded mandates, and PATCH for
clarifications that do not change expected behavior. Every specification, plan, task list, and
pull request review MUST confirm compliance with these principles. Non-compliant changes MUST be
corrected or granted a documented exception before merge or release.

**Version**: 1.1.0 | **Ratified**: 2026-04-13 | **Last Amended**: 2026-04-13
