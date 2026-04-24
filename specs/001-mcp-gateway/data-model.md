# Data Model: Initial Production MCP Gateway

## Overview

The gateway is a policy-enforcing service. Most entities are domain models and integration-backed
aggregates rather than feature-owned persistent tables. Source-of-truth tenant configuration,
entitlements, and lifecycle state remain in upstream platform systems.

## Entities

### 1. Tenant

| Field | Type | Notes |
|---|---|---|
| companyId | string | Trusted tenant identifier from canonical JWT; primary key in gateway context |
| displayName | string | Human-readable tenant name for admin-facing telemetry only |
| status | enum | `Active`, `Suspended`, `Deleted`, `PendingOnboarding` |
| authMode | enum | `SaaSManaged`, `Federated` |
| entitlementVersion | string | Version/etag used for cache validation |
| rateLimitPolicyId | string | Tenant-specific concurrency / throughput policy |
| allowedOrigins | string[] | Approved MCP client origins if tenant-specific restrictions apply |

**Validation rules**
- `companyId` must be present in the canonical token for every authenticated request.
- `status` must be `Active` before capability discovery or invocation succeeds.
- Tenant metadata from downstream services must never override the authenticated `companyId`.

**Relationships**
- One `Tenant` has many `CapabilityEntitlement` records.
- One `Tenant` has many `McpSession` records.
- One `Tenant` has one active `TenantIdentityConfiguration`.

### 2. UserIdentity

| Field | Type | Notes |
|---|---|---|
| userId | string | Trusted user identifier from canonical JWT |
| companyId | string | Tenant association from canonical JWT |
| subject | string | Canonical token subject |
| displayName | string? | Optional non-sensitive display name |
| roles | string[] | Platform-issued authorization roles |
| scopes | string[] | Canonical token scopes / permissions |
| authSource | enum | `SaaSManaged`, `Federated` |
| tokenId | string | JWT `jti` for audit/correlation |

**Validation rules**
- `userId` and `companyId` must both be present and internally consistent.
- Missing or conflicting claims result in authentication failure before session creation.
- Only minimum required identity attributes may enter logs or audit projections.

**Relationships**
- One `UserIdentity` belongs to one `Tenant`.
- One `UserIdentity` can own many `McpSession` and `CapabilityInvocation` records.

### 3. CanonicalAccessToken

| Field | Type | Notes |
|---|---|---|
| issuer | string | Trusted platform issuer |
| audience | string | Gateway audience |
| issuedAtUtc | datetime | Token issuance instant |
| expiresAtUtc | datetime | Token expiration instant |
| companyId | string | Trusted tenant claim |
| userId | string | Trusted user claim |
| subject | string | Subject identifier |
| scopes | string[] | Granted scopes |
| roles | string[] | Granted roles |
| jti | string | Unique token id |

**Validation rules**
- Must pass issuer, audience, signature, lifetime, and clock-skew checks.
- Gateway rejects expired, malformed, or non-platform-issued tokens.
- Gateway rejects direct customer IdP tokens even if cryptographically valid.

**Relationships**
- Produces one `Tenant` context and one `UserIdentity` context.
- Is attached to one or more `AuditEvent` records for trust decisions.

### 4. TenantIdentityConfiguration

| Field | Type | Notes |
|---|---|---|
| companyId | string | Tenant identifier |
| mode | enum | `SaaSManaged`, `Federated` |
| federationProvider | string? | External IdP reference when federated |
| trustStatus | enum | `Ready`, `Misconfigured`, `Disabled` |
| canonicalIssuer | string | Expected platform token issuer |
| lastValidatedUtc | datetime | Last successful trust/config validation |

**Validation rules**
- Used by upstream platform trust systems and by the gateway only as read-only support metadata.
- `trustStatus != Ready` blocks access even when token claims are syntactically valid.

**Relationships**
- One-to-one with `Tenant`.

### 5. CapabilityEntitlement

| Field | Type | Notes |
|---|---|---|
| entitlementId | string | Stable identifier |
| companyId | string | Tenant identifier |
| capabilityName | string | Stable MCP tool/resource/prompt name |
| allowedActions | string[] | Allowed discovery/invocation actions |
| requiredScopes | string[] | Required scopes/roles |
| enabled | bool | Effective availability flag |
| concurrencyLimit | int | Tenant or capability-specific concurrency ceiling |
| rateLimitWindow | string | Policy window label/config reference |

**Validation rules**
- Capability names and parameter contracts remain stable across tenants unless intentionally absent.
- Discovery omits disabled/unentitled capabilities rather than exposing inaccessible internals.
- Invocation requires tenant entitlement and user authorization to both succeed.

**Relationships**
- Many entitlements belong to one `Tenant`.
- Many entitlements may be referenced by `CapabilityInvocation`.

### 6. McpSession

| Field | Type | Notes |
|---|---|---|
| sessionId | string? | SDK session identifier; null when stateless HTTP transport is used |
| companyId | string | Bound tenant context |
| userId | string | Bound user context |
| clientId | string? | Connector/client identifier derived from MCP initialize metadata when supplied |
| transport | enum | `StreamableHttpStateless`, `StreamableHttpStateful` |
| state | enum | `Opening`, `Active`, `Degraded`, `Closing`, `Closed`, `Denied` |
| openedAtUtc | datetime | Session or request-context start |
| lastActivityUtc | datetime | Request activity timestamp |
| correlationId | string | Trace/correlation seed |

**Validation rules**
- Session tenant/user binding is immutable once established.
- Denied sessions must not expose capability data.
- In stateless mode, the logical session is request-scoped and must not require sticky routing or
  `MCP-Session-Id`.
- Session state transitions must honor cancellation, shutdown, and dependency-health changes.

**Relationships**
- Belongs to one `Tenant` and one `UserIdentity`.
- Has many `CapabilityInvocation` and `AuditEvent` records.

**State transitions**
- `Opening -> Active` after token validation, tenant resolution, and entitlement initialization.
- `Opening -> Denied` on authn/authz/tenant validation failure.
- `Active -> Degraded` when a dependency outage requires fail-closed behavior for protected actions.
- `Active|Degraded -> Closing -> Closed` during request completion, client disconnect, or host shutdown.

### 7. CapabilityToolBinding

| Field | Type | Notes |
|---|---|---|
| capabilityName | string | Stable MCP tool name exposed to clients |
| toolTypeName | string | Host-layer class marked with `McpServerToolTypeAttribute` |
| methodName | string | Method marked with `McpServerToolAttribute` |
| description | string | Connector-visible description |
| requiredScopes | string[] | Additional scopes/roles required for invocation |
| entitlementKey | string | Stable entitlement key used for filtered discovery |
| enabled | bool | Deployment/runtime registration flag |

**Validation rules**
- Capability names must stay stable across tenants unless intentionally absent from discovery.
- Binding metadata must not embed tenant-specific values.
- Discovery filtering must use `entitlementKey` and current tenant/user policy before exposing the tool.

**Relationships**
- One `CapabilityToolBinding` maps to one logical capability implementation.
- One `CapabilityEntitlement` may authorize one or more `CapabilityToolBinding` records.

### 8. CapabilityInvocation

| Field | Type | Notes |
|---|---|---|
| invocationId | string | Stable request identifier |
| sessionId | string | Owning session |
| companyId | string | Tenant context |
| userId | string | User context |
| capabilityName | string | Invoked MCP capability |
| requestHash | string | Idempotency / replay-support fingerprint when applicable |
| status | enum | `Accepted`, `Running`, `Succeeded`, `Failed`, `Denied`, `TimedOut`, `Cancelled` |
| startedAtUtc | datetime | Start timestamp |
| completedAtUtc | datetime? | Completion timestamp |
| failureCategory | enum? | `Authentication`, `Authorization`, `TenantState`, `Dependency`, `Validation`, `Timeout` |

**Validation rules**
- Capability must belong to the tenant's entitlement set at invocation time.
- Request processing must be cancellable and respect timeout budgets.
- Responses must not leak data across tenants or expose secret/internal details.

**Relationships**
- Belongs to one `McpSession`, one `Tenant`, and one `UserIdentity`.
- Produces one or more `AuditEvent` records.

**State transitions**
- `Accepted -> Running -> Succeeded|Failed|TimedOut|Cancelled`
- `Accepted -> Denied` if authorization or tenant state becomes invalid before execution starts.

### 9. AuditEvent

| Field | Type | Notes |
|---|---|---|
| eventId | string | Unique audit id |
| eventType | enum | `ConnectionAttempt`, `TokenValidated`, `TokenRejected`, `TenantResolved`, `AuthorizationDenied`, `CapabilityInvoked`, `CapabilityCompleted`; optionally `AdminConfigChanged` when the gateway owns an administrative configuration surface |
| companyId | string? | Tenant identifier when known |
| userId | string? | User identifier when known |
| sessionId | string? | Related session |
| invocationId | string? | Related invocation |
| outcome | enum | `Success`, `Failure`, `Denied`, `Recovered` |
| occurredAtUtc | datetime | Timestamp |
| correlationId | string | Trace/correlation id |
| detailCode | string | Stable machine-readable reason code |

**Validation rules**
- Audit events must omit raw tokens, secrets, and cross-tenant payloads.
- Security and usage events required by FR-009 must always produce a record or a compensating error.
- `AdminConfigChanged` is emitted only if a gateway-owned administrative configuration surface exists.

**Relationships**
- May relate to `CanonicalAccessToken`, `McpSession`, `CapabilityInvocation`, `Tenant`, and
  `UserIdentity`.

## Key Value Objects

- **TenantContext**: immutable tuple of `companyId`, `userId`, `roles`, `scopes`, `authSource`,
  `correlationId`.
- **CapabilityDescriptor**: stable capability name, description, parameter schema reference, and
  entitlement metadata used during discovery.
- **DiscoverySummary**: successful discovery envelope containing `availableCapabilities` plus optional
  `emptyReason` (`NoEntitlement` or `NoConfiguredCapabilities`) when the returned capability list is
  empty.
- **McpClientIdentity**: sanitized client metadata derived from MCP initialize input (for example
  `clientInfo.name`, version, origin, user agent) used only for audit, throttling, and diagnostics.
- **HealthSnapshot**: startup/liveness/readiness state plus dependency summaries used by probe
  endpoints and operational telemetry.

## Cross-Entity Rules

- Tenant identity comes only from trusted JWT claims, never from route, body, or client-selected
  tenant identifiers.
- Every cache key, audit record, and authorization decision must carry `companyId` context.
- Suspended/deleted tenants and misconfigured trust states fail closed for discovery and invocation.
- When discovery yields zero capabilities, the response remains successful and carries an explicit
  empty reason of `NoEntitlement` or `NoConfiguredCapabilities`.
- Loss of a customer-managed identity provider after canonical token issuance does not invalidate an
  already-authenticated canonical session; only new sign-ins or token issuance are blocked upstream.
- Connector-visible errors must map to stable machine-readable categories without revealing internal
  infrastructure details.
