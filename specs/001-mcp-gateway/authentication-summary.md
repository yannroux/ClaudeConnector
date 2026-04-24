# Authentication Summary

## How It Works

Claude Code connects to the MCP Gateway using **OAuth 2.1 with PKCE**. On first use, the gateway returns a 401, Claude Code discovers the Authorization Server via well-known metadata endpoints (RFC 9728 / RFC 8414), opens a browser for user login, and exchanges the authorization code for a JWT access token. Every subsequent request carries this token as a `Bearer` header.

The gateway is **stateless** -- every request is independently authenticated. No server-side sessions, no sticky affinity.

## Identity Modes

Each tenant is configured as one of:

| Mode | How user authenticates | `authSource` claim |
|---|---|---|
| **SaaSManaged** | Directly with the platform IdP | `SaaSManaged` |
| **Federated** | Via customer's own IdP (Entra ID, Okta, etc.), validated by the platform before canonical token issuance | `Federated` |

Both modes produce the **same canonical JWT format** -- the gateway never contacts customer IdPs directly. The `authSource` claim is validated against the tenant's configured mode to prevent cross-mode token replay.

## Gateway Auth Pipeline (per request)

1. **Readiness check** -- reject with 503 if dependencies are down
2. **JWT validation** -- signature (HS256), issuer, audience, expiry, algorithm pinning
3. **Claims extraction** -- `companyId`, `userId`, `authSource`, scopes, roles
4. **Tenant resolution** -- lookup by `companyId`, verify Active status
5. **Origin validation** -- check `Origin` header against tenant's allowed list
6. **Identity evaluation** -- trust status is `Ready`, issuer matches, `authSource` matches tenant mode
7. **Session creation** -- per-request `McpSession` with tenant context
8. **MCP handling** -- tool discovery filtered by entitlements, tool invocation gated by scopes and rate limits

## Required JWT Claims

| Claim | Purpose |
|---|---|
| `companyId` | Tenant isolation |
| `userId` | User identity |
| `iss`, `aud`, `sub`, `jti`, `exp`, `iat` | Standard JWT validation |
| `authSource` (optional, defaults to `SaaSManaged`) | Identity mode enforcement |
| `scope`/`scp`, `roles` (optional) | Authorization |

## Platform IdP: Microsoft Entra ID

Entra ID serves as the Authorization Server. Key differences from the base design:

- **RS256** signing (asymmetric, via JWKS) instead of HS256 (symmetric, static key)
- Custom claims (`companyId`, `userId`, `authSource`) injected via a **Custom Claims Provider** -- an Azure Function called at token issuance time
- Federation with customer IdPs handled natively by Entra ID

## Azure Infrastructure

- **AKS** with workload identity (no stored credentials)
- **Key Vault** for signing keys, issuer, and audience config (loaded at startup only)
- **APIM** (proposed) as public ingress for TLS termination, rate limiting, CORS, JWT pre-validation, and OAuth metadata hosting
- Gateway still performs full validation behind APIM (defense in depth)

## Error Codes

| Code | HTTP | Meaning |
|---|---|---|
| `authentication_failed` | 401 | Invalid/expired token |
| `tenant_context_invalid` | 403 | Missing claims or unknown tenant |
| `authorization_denied` | 403 | Tenant suspended, origin blocked, insufficient scope |
| `capability_unavailable` | 429/503 | Rate limited or capability disabled |
| `service_unavailable` | 503 | Gateway not ready |
