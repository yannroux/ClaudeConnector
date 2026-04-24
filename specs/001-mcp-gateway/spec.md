# Feature Specification: Initial Production MCP Gateway

**Feature Branch**: `001-deliver-mcp-gateway`  
**Created**: 2026-04-13  
**Status**: Draft  
**Input**: User description: "Initial delivery of a production MCP application in C# using clean architecture, deployed as a Docker image on Azure Kubernetes Service, in a multi-tenant SaaS context with tenant routing from trusted JWT claims (companyId, userId), supporting both tenant-managed IdP and SaaS authentication via a platform-issued canonical JWT, exposing a public remote MCP gateway model suitable for Claude/remote connectors, with Azure-native health probes, observability, and secure configuration."

## Clarifications

### Session 2026-04-14

- Q: When an authenticated client has zero available capabilities, how should the gateway represent that result? → A: Return a successful discovery response with an empty capability list plus an explicit reason distinguishing lack of entitlement from no configured capabilities.
- Q: Which client scope should the first release support? → A: Support remote clients that follow the published gateway contract and authentication requirements, while formally validating approved pilot connectors first.
- Q: If a customer-managed identity provider becomes unavailable after a canonical session is established, how should the gateway treat the existing session? → A: Continue honoring the canonical session until the canonical token expires or becomes invalid; only new sign-ins or token issuance are affected by the outage.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Secure Remote Tenant Access (Priority: P1)

As an authenticated end user, I want to connect a remote MCP client that follows the published gateway contract and authentication requirements to the service and invoke approved product capabilities for my company so that I can use AI-assisted workflows without risking cross-tenant data exposure.

**Why this priority**: This is the core product outcome. Without secure tenant-aware remote access, the gateway does not deliver value to customers or remote connector ecosystems.

**Independent Test**: Can be fully tested by connecting a remote MCP client that follows the published gateway contract and authentication requirements with a valid platform-issued token, discovering available capabilities, invoking an approved tenant-scoped capability, and confirming that results are returned only for that tenant.

**Acceptance Scenarios**:

1. **Given** a user has a valid platform-issued token containing trusted company and user identity claims, **When** the user connects through a remote MCP client that follows the published gateway contract and authentication requirements, **Then** the service establishes a session in the correct tenant context and exposes only capabilities available to that tenant and user.
2. **Given** a user presents a token with missing, invalid, expired, or conflicting tenant claims, **When** the user attempts to connect or invoke a capability, **Then** the service denies the request and returns a clear authentication or tenant-context error without exposing tenant data.

---

### User Story 2 - Flexible Customer Identity Federation (Priority: P2)

As a platform administrator, I want the service to support both SaaS-managed sign-in and tenant-federated sign-in while normalizing all successful authentication outcomes into the same trusted platform token so that customers can adopt the service without changing their identity strategy.

**Why this priority**: Customer onboarding depends on identity flexibility, but the product can still deliver initial value with a single trusted token model before broader federation options are expanded.

**Independent Test**: Can be fully tested by onboarding one tenant that uses the SaaS authentication path and one tenant that uses an external identity provider, confirming that both produce the same canonical identity claims for downstream MCP access decisions.

**Acceptance Scenarios**:

1. **Given** a tenant uses the SaaS authentication system, **When** an end user signs in successfully, **Then** the platform issues the canonical token required by the MCP gateway and the user can access only the tenant-authorized capabilities.
2. **Given** a tenant uses its own identity provider, **When** a user signs in through the approved federation path, **Then** the platform converts that successful sign-in into the same canonical token format before the MCP gateway accepts the session.

---

### User Story 3 - Operable Production Service (Priority: P3)

As a platform operations team member, I want the MCP gateway to be deployable, observable, and recoverable in the standard cloud environment so that customer access remains reliable and production issues can be detected and resolved quickly.

**Why this priority**: Production readiness protects customer trust and enables safe rollout, but it is valuable only after the gateway securely serves tenant-aware requests.

**Independent Test**: Can be fully tested by deploying the service into the target cloud environment, verifying health signaling, confirming secure configuration loading, exercising failure scenarios, and observing actionable logs, metrics, and alerts.

**Acceptance Scenarios**:

1. **Given** the service is deployed in the production hosting environment, **When** the platform checks startup, liveness, and readiness status, **Then** the service reports accurate health states that reflect whether it can safely accept tenant traffic.
2. **Given** a dependency failure, token validation issue, or tenant resolution outage occurs, **When** the service handles live traffic, **Then** the service degrades safely, preserves tenant isolation, and emits actionable operational signals for investigation.

---

### Edge Cases

- A platform-issued token that references a tenant that is suspended, deleted, or not entitled to the requested capability is denied before capability data is exposed, using the same connector-safe denial categories as other tenant-context failures.
- If a customer-managed identity provider becomes unavailable after a user has already established a valid canonical session, the gateway continues honoring the canonical token until it expires or becomes invalid; only new sign-ins or token issuance are affected by the outage.
- During the first release, the starter capabilities remain read-oriented and safe to retry after a timeout or transient network interruption, but the gateway does not yet provide explicit idempotency keys or replay-deduplication semantics for interrupted requests.
- How does the system prevent cached responses, connection state, or audit trails from mixing tenant data when many tenants are active at the same time?
- What happens when a user identity is valid but the required trusted claims do not agree with the tenant selected by the client or the capability being invoked?

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The system MUST provide a public remote MCP gateway that supports connection, capability discovery, and capability invocation for remote clients that follow the published gateway contract and authentication requirements, with formal first-release validation for approved pilot connectors.
- **FR-002**: The system MUST require a platform-issued canonical JWT before establishing an authenticated MCP session or serving any tenant-scoped request.
- **FR-003**: The system MUST reject arbitrary tenant identity provider tokens at the MCP boundary and accept only the canonical token issued by the platform trust layer.
- **FR-004**: The system MUST derive tenant and user context from trusted claims, including companyId and userId, and apply that context consistently to every session, request, response, audit event, and policy decision.
- **FR-005**: The system MUST support customer onboarding for both SaaS-managed authentication and customer-managed identity federation, provided both paths result in the same canonical platform token before MCP access is granted.
- **FR-006**: The system MUST expose only the capabilities, tenant data, and actions that the resolved tenant is entitled to use and the resolved user is authorized to perform.
- **FR-007**: The system MUST enforce tenant isolation across request processing, stored settings, transient state, logs, and any background work so that one tenant cannot access or infer another tenant's data.
- **FR-008**: The system MUST provide clear, connector-safe responses for authentication failures, authorization denials, invalid tenant context, unsupported client behavior, temporary service unavailability, and zero-capability discovery outcomes.
- **FR-009**: The system MUST record auditable security and usage events for connection attempts, token trust decisions, tenant resolution, authorization outcomes, and capability invocation. If this feature introduces a gateway-owned administrative configuration surface, those administrative configuration changes MUST also produce audit events.
- **FR-010**: The system MUST support secure tenant-aware rate and concurrency controls so that abusive or misconfigured traffic from one tenant does not materially degrade service for others.
- **FR-011**: The system MUST load environment-specific configuration and secrets through approved secure configuration mechanisms without embedding secrets in deployable artifacts.
- **FR-012**: The system MUST expose accurate startup, liveness, and readiness signals that reflect its ability to safely accept and process tenant traffic.
- **FR-013**: The system MUST support production deployment as a containerized service in the target managed cloud environment with repeatable rollout and rollback behavior.
- **FR-014**: The system MUST provide service boundaries that keep business rules, tenant-security enforcement, and external delivery concerns independently testable and changeable without requiring a redesign of the full service.

### Key Entities *(include if feature involves data)*

- **Tenant**: A customer organization identified by a trusted companyId and associated with entitlements, identity configuration, service status, and tenant-scoped policies.
- **User Identity**: The authenticated person represented by trusted claims such as userId, tenant association, and authorization attributes used for access decisions and audit trails.
- **Canonical Access Token**: The platform-issued security artifact that proves identity and tenant context to the MCP gateway regardless of whether the user authenticated through the SaaS sign-in path or a customer-managed identity provider.
- **Tenant Identity Configuration**: The tenant-level definition of whether authentication is SaaS-managed or customer-federated, plus the trust settings required for the platform to issue the canonical token.
- **MCP Session**: The active remote client connection bound to a single authenticated user and tenant context for capability discovery and invocation.
- **Capability Entitlement**: The set of allowed tools, actions, or data scopes a tenant and user may access through the MCP gateway.
- **Audit Event**: A time-stamped record of authentication, authorization, tenant routing, capability use, or any gateway-owned administrative change introduced by this feature, needed for security review and operational investigation.

## User Experience Consistency *(mandatory)*

- **Entry Points / Surfaces**: Public remote MCP connection endpoint, authentication handoff into the platform trust layer, capability discovery responses, capability invocation responses, and operational error messages returned to remote clients.
- **Consistency Rules**: Capability names, parameter names, and response structures must remain stable across tenants unless a capability is intentionally unavailable; tenant context must be inferred from trusted identity claims rather than entered manually by end users; validation and denial messages must use the same wording patterns across authentication, authorization, and tenant-routing failures.
- **User Feedback**: Successful connections should clearly indicate that the session is ready for capability use; empty capability lists must remain successful discovery responses with an explicit reason that distinguishes lack of entitlement from no configured capabilities; validation and security failures must tell the user what kind of issue occurred and whether retry, reauthentication, or administrator action is required, without exposing internal security details.
- **Change Management**: This feature establishes the first production-standard remote MCP access pattern for the product; future capabilities must reuse the same trust, naming, and response conventions unless a documented replacement path is introduced.

## Security, Identity & Tenant Isolation *(mandatory)*

- **Authentication Boundary**: User authentication may begin in either the SaaS sign-in experience or an approved customer-managed identity provider, but the MCP gateway trusts only the platform-issued canonical token after the platform has verified identity and normalized claims.
- **Canonical Session Continuity**: Once the platform has issued a valid canonical token, the gateway does not depend on continued availability of the customer-managed identity provider for that existing session; outage impact is limited to new sign-ins or token issuance until the upstream identity path recovers.
- **Tenant Context**: The gateway resolves tenant scope from trusted claims including companyId and resolves user identity from trusted claims including userId; that context must remain bound to the full session lifecycle and every downstream authorization decision.
- **Authorization / Isolation Rules**: Every request must be checked against tenant entitlement and user permission rules before discovery or invocation; the service must deny requests when tenant context is ambiguous, missing, suspended, or inconsistent; no shared state, cached content, or audit output may allow cross-tenant disclosure.
- **Secrets / Sensitive Data**: Tokens, secrets, tenant configuration, and personal identifiers must be handled as sensitive data; only the minimum required identity and tenant attributes may appear in logs, and any stored security evidence must support audit needs without exposing reusable credentials.

## Performance Requirements *(mandatory)*

- **Critical Paths**: Initial remote connection and authentication validation, capability discovery for an authenticated tenant user, typical short-running capability invocation, and failure handling when dependency or identity issues occur.
- **Budgets**: 95% of valid authenticated connection attempts should complete session establishment within 2 seconds; 95% of capability discovery responses should return within 1 second; 95% of short-running tenant-scoped capability invocations should return an initial result or accepted-processing response within 3 seconds; service restarts should return to a ready state within 60 seconds under normal operating conditions.
- **Validation Plan**: Verify these budgets through production-like load tests, concurrency tests across multiple tenants, failure-injection tests for identity and dependency outages, and pre-release checks that confirm health signaling and scale behavior under expected launch traffic.
- **Risk Areas**: Token trust validation, tenant entitlement lookups, noisy-neighbor traffic, large capability payloads, repeated client reconnects, and downstream dependency latency.

## Operational & Deployment Considerations *(mandatory)*

- **Container / Runtime Impact**: The service is expected to run as a containerized production workload with predictable startup behavior, non-interactive configuration, and environment-based deployment promotion from lower environments to production.
- **AKS / Azure Dependencies**: The production deployment target is Azure Kubernetes Service with secure ingress, workload identity, centralized secret management, and environment isolation appropriate for a multi-tenant SaaS platform; rollout plans must support safe scaling, restart, and rollback behavior.
- **Observability**: Operations must have structured logs, request traces, tenant-aware correlation, service health metrics, security event visibility, and alerting that distinguishes authentication failures, authorization denials, tenant-routing issues, dependency outages, and sustained performance degradation.
- **Resilience / Failure Modes**: If trusted token validation, tenant resolution, or downstream dependencies become unavailable, the service must fail closed for protected operations, surface actionable health signals, avoid cross-tenant leakage, and recover cleanly when dependencies return. If a customer-managed identity provider becomes unavailable after canonical token issuance, existing sessions continue until token expiry or invalidation, while new sign-ins or token issuance may fail until the upstream identity path recovers.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: At least 95% of authorized pilot users can connect a remote MCP client that follows the published gateway contract and authentication requirements and complete their first successful tenant-scoped capability invocation within 5 minutes without operator assistance.
- **SC-002**: At least 99% of valid authenticated connection attempts receive a definitive success or denial outcome within 2 seconds during normal operating conditions.
- **SC-003**: The production service maintains 99.9% availability for authenticated capability discovery and invocation during scheduled service hours, excluding planned maintenance windows.
- **SC-004**: Zero confirmed cross-tenant data exposure incidents occur during pilot and initial production rollout.
- **SC-005**: For 100% of high-severity authentication, authorization, or tenant-routing incidents, operations can identify the affected tenant, user, request path, and failure category from available telemetry within 15 minutes.

## Assumptions

- The initial delivery focuses on establishing the production-ready remote MCP gateway and a starter set of approved capabilities rather than exposing the full product surface on day one.
- A platform trust service already exists, or will be delivered in the same program, to issue the canonical JWT after validating either SaaS-managed sign-in or customer-federated sign-in.
- Tenant entitlements, user permissions, and tenant lifecycle status are available from authoritative platform records before production rollout.
- Administrative configuration for tenant identity, entitlements, and platform trust remains an upstream platform responsibility unless a gateway-owned administrative surface is explicitly added in a later slice of this feature.
- The first release formally validates compatibility with approved pilot connectors first, while broader client support is based on conformance to the published gateway contract and authentication requirements.
- The first release targets remote connector usage patterns; local developer-only workflows, bespoke tenant integrations, and non-standard client behavior are out of scope unless required for the approved pilot customers.
- The first release depends on read-oriented starter capabilities for safe client retry behavior; explicit request idempotency and replay-deduplication for interrupted workflows remain a later enhancement.
- The delivery team will use the organization's standard service stack and modular architecture conventions so downstream planning can optimize for maintainability, isolated testing, and cloud operations.
