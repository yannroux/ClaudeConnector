# Contract: Public MCP Gateway

## Purpose

Define the external MCP-facing contract for the public remote gateway used by approved pilot
connectors and other remote clients that conform to the published gateway and authentication
requirements.

## Endpoint

- **Base path**: `/mcp`
- **Transport**: MCP Streamable HTTP in **stateless** mode
- **Methods**:
  - `POST /mcp` for JSON-RPC requests, notifications, and responses
  - `GET /mcp` is not required for the initial stateless deployment because legacy/stateful SSE is
    disabled

## Authentication Contract

- Clients **must** present `Authorization: Bearer <platform-issued-jwt>`.
- The gateway trusts only the canonical platform-issued token.
- Tokens from customer IdPs are never accepted directly at the MCP boundary.
- Required trusted claims:
  - `companyId`
  - `userId`
  - `iss`
  - `aud`
  - `exp`
  - `sub`
  - `jti`
- Missing, expired, invalid, or conflicting claims yield a deny response before capability data is
  exposed.

## Tenant Resolution Contract

- Tenant context is derived only from trusted JWT claims.
- Route values, request bodies, tool arguments, or headers may help resource selection but may not
  override the authenticated tenant identity.
- If tenant state is `Suspended`, `Deleted`, unknown, or not entitled, the gateway denies discovery
  or invocation with a connector-safe authorization/tenant-context error.

## Session Contract

- The server operates in **stateless** MCP mode.
- `initialize` must use the standard MCP shape and include:
  - `protocolVersion`
  - `capabilities`
  - `clientInfo`
- The gateway may derive connector metadata from `clientInfo`, but never tenant identity.
- `MCP-Session-Id` is not required or emitted in the initial design.
- Every request re-establishes authenticated tenant context from the canonical token.
- Loss of customer-managed IdP availability after canonical token issuance does not invalidate an
  existing gateway session; only new sign-ins or token issuance are affected upstream.

## Discovery Contract

- Tool implementations are registered from classes marked with `McpServerToolTypeAttribute`, and
  executable methods are marked with `McpServerToolAttribute`.
- Discovery returns only capabilities enabled for the resolved tenant and authorized user, even if
  additional attributed tools are registered in the process.
- Capability names, parameter names, and response structures remain stable across tenants unless a
  capability is intentionally unavailable.
- When discovery returns zero capabilities, the response remains successful and includes
  `emptyReason` metadata with one of:
  - `no_configured_capabilities`
  - `no_entitlement`

## Invocation Contract

- Tool execution is implemented by attributed Host-layer tool classes that delegate to Application
  handlers.
- Every invocation is evaluated against:
  1. token trust
  2. tenant lifecycle state
  3. capability entitlement
  4. user authorization
  5. tenant-aware concurrency / rate policy
- Short-running invocations should return an initial result or accepted-processing response within
  3 seconds for 95% of valid requests.
- Long-running or streaming workflows must remain cancellation-aware.

## HTTP / Transport Expectations

- Clients should send `Accept: application/json, text/event-stream`.
- Clients should send a protocol-correct `initialize` request before assuming tool availability.
- The gateway validates `Origin` for browser-style or connector environments where applicable.
- `stdout` semantics do not apply because this is a hosted remote transport.
- The gateway returns JSON responses over streamable HTTP and does not depend on legacy SSE for the
  initial release.

## Error Contract

The gateway must use stable, connector-safe error categories and never expose secrets, raw tokens,
tenant data from other companies, or internal implementation details.

| Category | When used | Client guidance |
|---|---|---|
| `authentication_failed` | Invalid, missing, expired, or non-canonical token | Reauthenticate |
| `tenant_context_invalid` | Missing/conflicting `companyId` or `userId`, unknown tenant | Reauthenticate or contact admin |
| `authorization_denied` | User/tenant lacks entitlement or permission | Contact admin |
| `capability_unavailable` | Capability exists but is disabled or temporarily unavailable | Retry later or contact admin |
| `service_unavailable` | Dependency outage or fail-closed readiness issue | Retry later |
| `validation_failed` | Invalid request parameters | Correct request and retry |

## Observability Contract

- Each request/session carries correlation metadata suitable for traces and audit.
- Telemetry includes tenant-safe identifiers (`companyId`, `userId`, session/request ids) but never
  raw credentials or secrets.
- Security-relevant decisions produce auditable events.

## Compatibility Rules

- New capabilities may be added without breaking existing ones.
- Renames to existing capability names or parameter names require an explicit versioning/migration
  strategy.
- First-release formal compatibility validation covers approved pilot connectors first; broader
  remote client support is based on conformance to this published gateway contract.
- Any future alternative transports must preserve the same auth, tenant, and error semantics.
