# Quickstart: Initial Production MCP Gateway

## Prerequisites

- .NET 10 SDK
- Docker
- Python 3 (required by `deploy/debug/generate-local-debug-token.sh`)
- Optional for AKS validation: Azure CLI, kubectl, Helm/Kustomize
- Access to a platform-issued development JWT containing `companyId` and `userId` — generate one
  locally with `bash deploy/debug/generate-local-debug-token.sh` once `appsettings.json` is
  configured with an issuer, audience, and signing key

## Client Compatibility Scope

The first release formally validates approved pilot connectors first, but the gateway contract is
intended for remote MCP clients that conform to the published authentication and transport
requirements in `contracts/mcp-gateway.md`.

## Solution Layout

```text
src/
├── ClaudeConnector.McpGateway.Domain/
├── ClaudeConnector.McpGateway.Application/
├── ClaudeConnector.McpGateway.Infrastructure/
└── ClaudeConnector.McpGateway.Host/
```

## Local Configuration

Provide environment-backed settings; do not commit secrets.

Suggested variables:

```text
Authentication__Authority=https://login.example.com/
Authentication__Audience=claud4data-mcp-gateway
Gateway__AllowedOrigins__0=https://claude.ai
PlatformDependencies__TenantConfigBaseUrl=https://platform.example.com/tenant-config
PlatformDependencies__EntitlementsBaseUrl=https://platform.example.com/entitlements
PlatformDependencies__AuditSink=otlp
Azure__KeyVaultUri=https://<vault>.vault.azure.net/
Redis__ConnectionString=<only if distributed throttling/session state is enabled>
```

## Build and Test

```bash
dotnet restore
dotnet build
dotnet test
```

Expected test layers:

- Domain unit tests for tenant/auth rules
- Application unit tests for orchestration/use cases
- Contract tests for MCP discovery/invocation/error behavior
- Integration tests for JWT validation, tenant resolution, and dependency failure handling
- Performance tests for connection/discovery/invocation budgets

## Run Locally

```bash
dotnet run --project src/ClaudeConnector.McpGateway.Host
```

Expected local surfaces:

- MCP endpoint: `https://localhost:5001/mcp`
- Startup probe: `https://localhost:5001/health/startup`
- Liveness probe: `https://localhost:5001/health/live`
- Readiness probe: `https://localhost:5001/health/ready`

## Host Registration Pattern

The Host should register the official SDK transport and attributed tool types:

```csharp
builder.Services
    .AddMcpServer()
    .WithHttpTransport(options => options.Stateless = true)
    .WithToolsFromAssembly(typeof(SomeTenantToolType).Assembly);
```

Tool classes should live in Host and follow this pattern:

```csharp
[McpServerToolType]
public sealed class TenantToolType
{
    [McpServerTool]
    public async Task<object> TenantEchoAsync(/* typed args + injected services */)
    {
        // Delegate to Application handlers; do not embed business rules here.
    }
}
```

## Validate Authentication and Discovery

1. Acquire a platform-issued development token with valid `companyId` and `userId`.
2. Send a valid MCP `initialize` request against `/mcp`, for example:

   ```json
   {
     "jsonrpc": "2.0",
     "id": 1,
     "method": "initialize",
     "params": {
       "protocolVersion": "2025-03-26",
       "capabilities": {},
       "clientInfo": {
         "name": "local-test-client",
         "version": "1.0.0"
       }
     }
   }
   ```

3. Verify:
    - invalid or non-canonical tokens are denied before tool data is exposed
    - suspended or deleted tenants are denied before capability data is exposed
    - initialize succeeds with the standard MCP response shape
    - discovery returns only tenant-authorized attributed tools
    - zero-capability discovery remains successful and includes an explicit `emptyReason` value of
      `no_entitlement` or `no_configured_capabilities`
    - connector-visible errors are stable and non-sensitive

If a customer-managed identity provider becomes unavailable after canonical token issuance, existing
canonical sessions should remain valid until token expiry or invalidation; only new sign-ins or
token issuance should fail upstream.

## Remote Debug Example

Use the bundled shell example to hit a deployed endpoint directly:

```bash
export MCP_URL="https://your-remote-host/mcp"
export MCP_TOKEN="$(bash deploy/debug/generate-local-debug-token.sh)"
export CLIENT_NAME="remote-debug-client"
export MESSAGE="hello-from-remote-debug"
CURL_INSECURE=true
bash deploy/debug/remote-mcp-debug.sh
```

Optional:

- Set `ORIGIN` if your remote ingress validates origin headers.
- Set `CURL_INSECURE=true` when hitting a local/self-signed HTTPS endpoint.
- Override `CLIENT_VERSION` if you want the initialize payload to match a specific client build.
- Override `COMPANY_ID`, `USER_ID`, `SCOPES`, `AUTH_SOURCE`, or `LIFETIME_MINUTES` when generating the local debug token.

## First-Success Walkthrough (SC-001)

Use `deploy/debug/generate-local-debug-token.sh` and `deploy/debug/remote-mcp-debug.sh` together as
the operator-free first-success walkthrough for approved pilot connectors and contract-conformant
remote clients:

1. Start the host locally or point `MCP_URL` at a deployed environment.
2. Generate a canonical token and export it as `MCP_TOKEN`.
3. Run `bash deploy/debug/remote-mcp-debug.sh`.
4. Confirm `initialize`, `tools/list`, `tenant.echo`, and `tenant.health` all return successful
   tenant-scoped results without any operator-side configuration changes during the walkthrough.

## Retry / Idempotency Note

The first release ships only the read-oriented starter capabilities (`tenant.echo`, `tenant.health`)
for safe retry behavior after a timeout or transient interruption. The gateway does not yet expose
explicit idempotency keys or replay-deduplication semantics for interrupted requests.

## Build Container Image

```bash
docker build -f deploy/docker/Dockerfile -t claud4data-mcp-gateway:dev .
```

## AKS Deployment Flow

1. Publish the image to the approved registry.
2. Deploy AKS manifests from `deploy/aks/base/` and the appropriate `deploy/aks/overlays/` environment overlay.
3. Bind Kubernetes service account to Azure workload identity.
4. Configure ingress/TLS and allowed origins.
5. Verify startup, liveness, and readiness probes.
6. Confirm OpenTelemetry export, audit events, and tenant-safe logs.

## Release Readiness Checklist

- `dotnet build` succeeds
- `dotnet test` succeeds
- Docker image builds successfully
- Probe endpoints behave correctly in-cluster
- Performance budgets are met in production-like load tests
- Fail-closed behavior verified for invalid token, suspended tenant, and dependency outage scenarios
- First-success walkthrough evidence is captured from `deploy/debug/remote-mcp-debug.sh`
- Incident-triage evidence shows tenant, user, request path, and failure category can be recovered from tenant-safe telemetry
