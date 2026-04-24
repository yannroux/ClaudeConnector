# ClaudeConnector MCP Gateway

Production MCP gateway for the ClaudeConnector platform. Exposes tenant-scoped product capabilities as
MCP tools over a stateless streamable HTTP transport, secured by a platform-issued canonical JWT.

## Architecture

Clean Architecture — Domain → Application → Infrastructure + Host:

```
src/
├── ClaudeConnector.McpGateway.Domain/        # Tenant context, capabilities, identity, errors
├── ClaudeConnector.McpGateway.Application/   # Use-case handlers, port interfaces
├── ClaudeConnector.McpGateway.Infrastructure/# JWT validation, platform clients, telemetry, throttling
└── ClaudeConnector.McpGateway.Host/          # ASP.NET Core entry point, MCP tool types, health endpoints

tests/
├── ClaudeConnector.McpGateway.Domain.UnitTests/
├── ClaudeConnector.McpGateway.Application.UnitTests/
├── ClaudeConnector.McpGateway.ContractTests/
├── ClaudeConnector.McpGateway.IntegrationTests/
└── ClaudeConnector.McpGateway.PerformanceTests/

deploy/
├── docker/Dockerfile
├── debug/                               # Local token generation and walkthrough scripts
└── aks/base/ + aks/overlays/            # Kustomize manifests for AKS
```

## Prerequisites

- .NET 10 SDK
- Docker (for container build and AKS validation)
- Python 3 (for `deploy/debug/generate-local-debug-token.sh`)
- Azure CLI + kubectl (for AKS deployment only)

## Build and Test

```bash
dotnet restore
dotnet build
dotnet test
```

Test layers:

| Layer | Scope |
|---|---|
| Domain unit tests | Tenant/auth domain rules |
| Application unit tests | Use-case orchestration, clean-architecture dependencies |
| Contract tests | MCP discovery/invocation/error shape |
| Integration tests | JWT validation, tenant resolution, dependency failure handling |
| Performance tests | Connection, discovery, and invocation latency budgets |

## Run Locally

```bash
dotnet run --project src/ClaudeConnector.McpGateway.Host
```

Surfaces:

| Path | Purpose |
|---|---|
| `POST https://localhost:5001/mcp` | MCP JSON-RPC endpoint |
| `GET https://localhost:5001/health/startup` | Startup probe |
| `GET https://localhost:5001/health/live` | Liveness probe |
| `GET https://localhost:5001/health/ready` | Readiness probe |

## Authentication

The gateway trusts only the **platform-issued canonical JWT**. Tokens from customer identity
providers are never accepted directly at the MCP boundary.

Required trusted claims: `companyId`, `userId`, `iss`, `aud`, `exp`, `sub`, `jti`.

Missing, expired, invalid, or conflicting claims are denied before capability data is exposed.

Development `appsettings.json` ships with a test issuer and HMAC signing key for local use.
**Never commit production signing keys or rotate the dev key into production.**

To generate a local debug token:

```bash
export MCP_TOKEN="$(bash deploy/debug/generate-local-debug-token.sh)"
```

Override `COMPANY_ID`, `USER_ID`, `SCOPES`, `AUTH_SOURCE`, `LIFETIME_MINUTES`, `ISSUER`,
`AUDIENCE`, or `SIGNING_KEY` as needed.

## Client Compatibility

The gateway supports **remote MCP clients that conform to the published gateway contract** in
`specs/001-mcp-gateway/contracts/mcp-gateway.md`.

First-release formal compatibility validation covers **approved pilot connectors** first. Broader
remote client support is based on conformance to the published contract.

Conformant clients must:
- Present `Authorization: Bearer <platform-issued-jwt>` on every request.
- Send a valid `initialize` request with `protocolVersion`, `capabilities`, and `clientInfo` before
  assuming tool availability.
- Send `Accept: application/json, text/event-stream`.
- Operate in stateless mode — no `MCP-Session-Id` is issued or expected.

## Capability Discovery

Discovery returns only capabilities enabled for the resolved tenant and authorized user.

**Zero-capability discovery is a successful response.** When no tools are available the response
includes `emptyReason` with one of:

| Value | Meaning |
|---|---|
| `no_entitlement` | Tenant or user lacks entitlement for any capability |
| `no_configured_capabilities` | Tenant has no capabilities configured |

## Retry and Idempotency (MVP Scope)

The first release ships the read-oriented starter capabilities `tenant.echo` and `tenant.health`.
These are safe to retry after a timeout or transient interruption.

**Explicit idempotency keys and replay-deduplication semantics are deferred.** Do not design client
workflows that rely on exactly-once delivery semantics for this release.

## Canonical Session Continuity

Once the platform has issued a valid canonical token, the gateway does not recheck the upstream
customer-managed identity provider for that session. If a customer IdP becomes unavailable after
token issuance, the existing session remains valid until the canonical token expires or is
invalidated. Only new sign-ins or token issuance are affected by the upstream outage.

## First-Success Walkthrough (SC-001)

The operator-free first-success walkthrough for approved pilot connectors uses the two debug
scripts together:

```bash
# 1. Start the host
dotnet run --project src/ClaudeConnector.McpGateway.Host &

# 2. Generate a canonical token
export MCP_TOKEN="$(bash deploy/debug/generate-local-debug-token.sh)"

# 3. Point at local host and run the walkthrough
export MCP_URL="https://localhost:5001/mcp"
CURL_INSECURE=true bash deploy/debug/remote-mcp-debug.sh
```

Expected successful outputs for each step: `initialize`, `tools/list`, `tenant.echo`, and
`tenant.health`. A complete walkthrough requires no operator-side configuration changes after
the host is started and the token is generated.

## Error Categories

| Category | Client guidance |
|---|---|
| `authentication_failed` | Reauthenticate |
| `tenant_context_invalid` | Reauthenticate or contact admin |
| `authorization_denied` | Contact admin |
| `capability_unavailable` | Retry later or contact admin |
| `service_unavailable` | Retry later |
| `validation_failed` | Correct request and retry |

Errors never expose secrets, raw tokens, or cross-tenant data.

## Build Container Image

```bash
docker build -f deploy/docker/Dockerfile -t claud4data-mcp-gateway:dev .
```

The image runs on port `8080` as a stateless Linux workload.

## AKS Deployment Flow

1. Publish the image to the approved registry and update the image tag in
   `deploy/aks/overlays/<env>/kustomization.yaml`.
2. Create or update the Kubernetes Secret `claud4data-mcp-gateway-secrets` with
   `authentication-issuer`, `authentication-audience`, and `authentication-signing-key`.
3. Create or update the ConfigMap `claud4data-mcp-gateway-config` with
   `tenant-config-base-url`, `entitlements-base-url`, `key-vault-uri`, and `allowed-origin`.
4. Apply the overlay:
   ```bash
   kubectl apply -k deploy/aks/overlays/dev/    # dev
   kubectl apply -k deploy/aks/overlays/prod/   # prod
   ```
5. Bind the Kubernetes service account `claud4data-mcp-gateway` to an Azure workload identity with
   Key Vault and platform dependency access.
6. Verify the startup probe (`/health/startup`), readiness probe (`/health/ready`), and
   liveness probe (`/health/live`) all report healthy.
7. Confirm OpenTelemetry export, audit events, and tenant-safe structured logs are flowing.
8. Run `deploy/debug/remote-mcp-debug.sh` against the deployed endpoint to capture
   first-success walkthrough evidence for SC-001.

Rollback: re-apply the previous image tag via the same `kubectl apply -k` command.

## Configuration Reference

| Variable | Source | Purpose |
|---|---|---|
| `Authentication__Issuer` | Secret | Expected JWT issuer |
| `Authentication__Audience` | Secret | Expected JWT audience |
| `Authentication__SigningKey` | Secret | HMAC key for dev; use Key Vault reference in production |
| `Gateway__AllowedOrigins__0..N` | ConfigMap | Allowed CORS/connector origins |
| `PlatformDependencies__TenantConfigBaseUrl` | ConfigMap | Tenant configuration service base URL |
| `PlatformDependencies__EntitlementsBaseUrl` | ConfigMap | Entitlements service base URL |
| `PlatformDependencies__AuditSink` | ConfigMap | Audit output (`otlp` or `none`) |
| `Azure__KeyVaultUri` | ConfigMap | Azure Key Vault URI for managed secrets |
| `Redis__ConnectionString` | Secret | Required only when `Gateway__EnableDistributedThrottling` is `true` |

## Spec and Contract Reference

| Document | Purpose |
|---|---|
| `specs/001-mcp-gateway/spec.md` | Feature specification and acceptance scenarios |
| `specs/001-mcp-gateway/plan.md` | Implementation plan and constitution check |
| `specs/001-mcp-gateway/quickstart.md` | Developer walkthrough with code examples |
| `specs/001-mcp-gateway/contracts/mcp-gateway.md` | Public MCP gateway contract |
| `specs/001-mcp-gateway/contracts/health-and-runtime.md` | Health probe contract |
| `specs/001-mcp-gateway/data-model.md` | Domain model reference |
# ClaudeConnector
