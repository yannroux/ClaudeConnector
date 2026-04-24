# Contract: Health and Runtime Surface

## Purpose

Define the deployment-facing interface consumed by AKS, operators, and platform automation.

## Health Probe Endpoints

### `GET /health/live`

- Returns success when the process is alive and able to serve its event loop.
- Does not require all downstream dependencies to be healthy.
- Intended for container liveness probes only.

### `GET /health/ready`

- Returns success only when the gateway can safely accept tenant traffic.
- Must fail when any of the following make protected operations unsafe:
  - token validation metadata unavailable
  - tenant resolution / entitlement dependency unavailable
  - required distributed coordination dependency unavailable when enabled
  - configuration/secrets not loaded
- The response body returns `status` and `ready` fields only. Internal dependency details are not exposed to prevent information disclosure to unauthenticated callers.

### `GET /health/startup`

- Returns success only after startup initialization has completed.
- Used to protect slow cold-start paths and avoid premature restarts during boot.

## Runtime Contract

- The service runs as a **stateless Linux container** on AKS under a non-root user with a read-only root filesystem.
- It must honor SIGTERM / Kubernetes termination and stop accepting new work before forced exit.
- Outstanding requests must respect cancellation tokens and complete or fail closed during drain.

## Configuration Contract

Configuration is environment-backed and/or managed-service-backed only.

Required runtime configuration groups:

- `Authentication`
  - canonical token issuer
  - audience
  - JWKS/metadata authority
- `PlatformDependencies`
  - tenant configuration service endpoint
  - entitlement / authorization service endpoint
  - audit sink endpoint or topic
- `Azure`
  - workload identity enabled
  - Key Vault URI (if used)
- `Gateway`
  - allowed origins
  - request timeout / concurrency settings
  - feature flags for resumability / distributed throttling

## Security Contract

- No secrets are committed to the repository or container image.
- Azure resource access uses workload identity / managed identity patterns.
- Probe endpoints must not disclose secrets, stack traces, or sensitive tenant data.
- The container must run as a non-root user (UID/GID 1654) with a read-only root filesystem.
- Kubernetes deployments must include a restrictive `securityContext` (runAsNonRoot, drop ALL capabilities, disallow privilege escalation, seccomp RuntimeDefault).
- JWT validation must constrain the allowed algorithm to HS256 and validate signing key presence and minimum length at startup.
- User-supplied HTTP headers (e.g. `X-Correlation-Id`, `X-Client-Id`) must be sanitized before reflection into responses or telemetry.
- Request body size must be bounded (1 MB Kestrel limit) and JSON parsing must enforce a maximum nesting depth.
- Security response headers (`X-Content-Type-Options`, `X-Frame-Options`, `Content-Security-Policy`, `Referrer-Policy`, `Permissions-Policy`, `Cache-Control`, `Strict-Transport-Security`) must be set on all responses.

## Telemetry Contract

- Emit structured logs, traces, and metrics through OpenTelemetry-compatible exporters.
- Include correlation ids and tenant-safe dimensions needed to identify affected tenant, user,
  request path, and failure category for high-severity incidents.
- Distinguish at least:
  - authentication failures
  - authorization denials
  - tenant-routing failures
  - downstream dependency outages
  - sustained latency/performance degradation

## Resilience Contract

- Fail closed for protected operations when trust, tenant, or entitlement dependencies are unsafe.
- Support retry-friendly responses for transient downstream failures.
- Use bounded timeouts, circuit-breaking/retry policy where safe, and backpressure/rate limiting to
  reduce noisy-neighbor impact.
- If a customer-managed identity provider becomes unavailable after canonical token issuance,
  existing sessions remain valid until token expiry or invalidation while new sign-ins or token
  issuance may fail upstream.

## Deployment Validation Contract

Release candidates must pass:

1. `dotnet build`
2. `dotnet test`
3. Docker image build
4. Probe verification in a production-like environment
5. Performance validation for connection/discovery/invocation budgets
6. Availability evidence supporting SC-003 in production-like conditions
7. Incident-triage evidence showing SC-005 data is recoverable from tenant-safe telemetry
