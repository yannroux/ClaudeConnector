# Authentication Workflow: Claude Code Remote Connectors

## How Claude Code Authenticates with Remote MCP Servers

### MCP Authorization Specification

The MCP specification mandates **OAuth 2.1** as the authorization protocol for all HTTP-based transports, including Streamable HTTP. In this model the MCP server acts as an OAuth 2.1 **Resource Server**, the MCP client (Claude Code) acts as an OAuth 2.1 **Client**, and an external **Authorization Server** is responsible for authenticating the user and issuing access tokens.

The specification relies on three key RFCs:

| Standard | Role |
|---|---|
| OAuth 2.1 (Authorization Code + PKCE) | Core grant type for obtaining tokens |
| RFC 9728 — OAuth 2.0 Protected Resource Metadata | Allows the MCP server to advertise which Authorization Server it trusts |
| RFC 8414 — OAuth 2.0 Authorization Server Metadata | Allows the client to discover authorization, token, and registration endpoints |

### End-to-End OAuth Flow: Claude Code to MCP Gateway

The sequence below shows what happens when a user adds the ClaudeConnector MCP Gateway as a remote connector in Claude Code for the first time.

```
Claude Code           MCP Gateway              Authorization Server         Browser
    |                     |  (Resource Server)      (Platform IdP)              |
    |                     |                          |                          |
    |  1. POST /mcp       |                          |                          |
    |  (no token)         |                          |                          |
    |-------------------->|                          |                          |
    |                     |                          |                          |
    |  2. 401 Unauthorized|                          |                          |
    |  WWW-Authenticate:  |                          |                          |
    |  Bearer resource_   |                          |                          |
    |  metadata=<url>     |                          |                          |
    |<--------------------|                          |                          |
    |                                                |                          |
    |  3. GET /.well-known/oauth-protected-resource  |                          |
    |-------------------->|                          |                          |
    |  { authorization_   |                          |                          |
    |    servers: [...] } |                          |                          |
    |<--------------------|                          |                          |
    |                                                |                          |
    |  4. GET /.well-known/oauth-authorization-server                           |
    |----------------------------------------------->|                          |
    |  { authorization_endpoint, token_endpoint,     |                          |
    |    registration_endpoint, ... }                |                          |
    |<-----------------------------------------------|                          |
    |                                                |                          |
    |  5. POST /register (Dynamic Client Registration, if supported)            |
    |----------------------------------------------->|                          |
    |  { client_id, client_secret (if confidential) }                           |
    |<-----------------------------------------------|                          |
    |                                                                           |
    |  6. Generate code_verifier + code_challenge (PKCE)                        |
    |                                                                           |
    |  7. Open browser to authorization_endpoint                                |
    |     ?response_type=code                                                   |
    |     &client_id=<client_id>                                                |
    |     &redirect_uri=http://localhost:<port>/callback                         |
    |     &code_challenge=<S256 hash>                                           |
    |     &code_challenge_method=S256                                           |
    |     &scope=<requested scopes>                                             |
    |     &resource=https://gateway.example.com/mcp                             |
    |-------------------------------------------------------------------------->|
    |                                                                           |
    |                                                |  8. User authenticates   |
    |                                                |<------------------------>|
    |                                                |  9. User grants consent  |
    |                                                |<------------------------>|
    |                                                                           |
    |  10. Redirect to localhost with authorization code                         |
    |<--------------------------------------------------------------------------|
    |                                                |                          |
    |  11. POST /token                               |                          |
    |      grant_type=authorization_code             |                          |
    |      &code=<authorization_code>                |                          |
    |      &code_verifier=<original verifier>        |                          |
    |      &resource=https://gateway.example.com/mcp |                          |
    |----------------------------------------------->|                          |
    |  { access_token, refresh_token, expires_in }   |                          |
    |<-----------------------------------------------|                          |
    |                                                |                          |
    |  12. POST /mcp                                 |                          |
    |  Authorization: Bearer <access_token>          |                          |
    |-------------------->|                          |                          |
    |                     | 13. Validate token        |                          |
    |                     | 14. Establish session      |                          |
    |  15. JSON-RPC response                         |                          |
    |<--------------------|                          |                          |
```

### Step-by-Step Breakdown

#### 1. Initial Unauthenticated Request

Claude Code sends its first `POST /mcp` request without an `Authorization` header. The gateway responds with **HTTP 401 Unauthorized** and a `WWW-Authenticate` header that points to its Protected Resource Metadata document.

#### 2. Protected Resource Metadata Discovery (RFC 9728)

Claude Code fetches `/.well-known/oauth-protected-resource` from the gateway. This JSON document declares:

- `resource` — The gateway's resource identifier (its URL)
- `authorization_servers` — URLs of Authorization Servers the gateway trusts
- `bearer_methods_supported` — How tokens should be presented (e.g., `header`)
- `scopes_supported` — Scopes the resource understands

This tells Claude Code *where* to obtain a token and *what scopes* to request.

#### 3. Authorization Server Metadata Discovery (RFC 8414)

Claude Code fetches `/.well-known/oauth-authorization-server` from the Authorization Server URL discovered in step 2. This document contains:

- `authorization_endpoint` — Where to redirect the user for login
- `token_endpoint` — Where to exchange the authorization code for tokens
- `registration_endpoint` — Where to dynamically register as a client (if supported)
- `scopes_supported`, `grant_types_supported`, `code_challenge_methods_supported`

#### 4. Dynamic Client Registration (Optional)

If the Authorization Server supports Dynamic Client Registration (DCR), Claude Code registers itself as an OAuth client automatically. This eliminates the need for administrators to pre-register client IDs for every Claude Code installation. If DCR is not supported, the administrator must provide a `client_id` (and optionally `client_secret`) when configuring the remote connector.

#### 5. PKCE Code Challenge Generation

Claude Code generates a cryptographically random `code_verifier` and derives a `code_challenge` using SHA-256. PKCE (Proof Key for Code Exchange) prevents authorization code interception attacks — critical because Claude Code's redirect URI is `http://localhost:<port>/callback`.

#### 6. Browser-Based Authorization

Claude Code opens the user's default browser to the Authorization Server's `authorization_endpoint` with:

- `response_type=code` — Authorization Code grant
- `client_id` — From registration or configuration
- `redirect_uri=http://localhost:<port>/callback` — Local callback listener
- `code_challenge` + `code_challenge_method=S256` — PKCE
- `scope` — Requested permissions
- `resource` — The MCP gateway URL (per RFC 8707, Resource Indicators for OAuth 2.0)

The user authenticates and grants consent for the requested scopes. The login experience depends on the tenant's identity mode:

- **SaaSManaged** — The user authenticates directly with the platform IdP (email + password, platform SSO, MFA)
- **Federated** — The platform IdP redirects to the customer's own IdP (e.g., Microsoft Entra ID, Okta). The user authenticates with corporate SSO, and the platform validates the federation assertion before issuing the canonical token

#### 7. Authorization Code Exchange

After the user approves, the Authorization Server redirects the browser to Claude Code's local callback with an authorization code. Claude Code exchanges this code at the `token_endpoint`, presenting the original `code_verifier` for PKCE validation.

The Authorization Server returns:

- `access_token` — The canonical JWT that the gateway will validate. Contains `authSource: "SaaSManaged"` or `authSource: "Federated"` depending on how the user authenticated upstream.
- `refresh_token` — Used to obtain new access tokens when the current one expires. For Federated tenants, refresh may require the customer IdP to remain available.
- `expires_in` — Token lifetime in seconds

#### 8. Token Storage

Claude Code stores tokens in the system's secure credential storage (macOS Keychain, OS credential manager, or encrypted file). Tokens are never written to plaintext configuration files. When the access token expires, Claude Code uses the refresh token to obtain a new one without re-prompting the user.

### Connector Configuration in Claude Code

Users add the gateway as a remote MCP server using the CLI:

```bash
claude mcp add --transport http --scope user claud4data-gateway https://gateway.example.com/mcp
```

Or by editing the JSON configuration directly in `~/.claude.json`:

```json
{
  "mcpServers": {
    "claud4data-gateway": {
      "type": "http",
      "url": "https://gateway.example.com/mcp"
    }
  }
}
```

If the Authorization Server does not support Dynamic Client Registration, the administrator provides the OAuth client credentials:

```bash
claude mcp add --transport http --scope user claud4data-gateway https://gateway.example.com/mcp \
  --header "X-Client-Id: claude-code-remote"
```

Authentication is triggered automatically on first use. Running `/mcp` in Claude Code or invoking a tool that requires the gateway will start the browser-based OAuth flow if no valid token is cached.

### What the Gateway Receives

After the OAuth flow completes, every subsequent request from Claude Code to the gateway carries the access token as a standard Bearer token:

```http
POST /mcp HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIs...
```

The gateway does not participate in the OAuth flow itself — it never issues tokens, manages redirects, or handles refresh. It only validates the JWT it receives. From the gateway's perspective, the token is a canonical platform-issued JWT regardless of whether Claude Code obtained it via OAuth 2.1, a CLI tool, or any other mechanism.

---

## Identity Modes: SaaSManaged vs Federated

The platform supports two identity modes. Each tenant is configured with exactly one mode, and the gateway enforces that the token's `authSource` claim matches the tenant's configured mode.

### SaaSManaged — Platform-Managed Authentication

The platform IdP owns the entire user lifecycle: registration, credential storage, MFA, and token issuance. The user authenticates directly with the platform.

```
User (Browser)           Platform IdP              MCP Gateway
    |                        |                         |
    | 1. Login               |                         |
    |  (email + password,    |                         |
    |   SSO, MFA, etc.)      |                         |
    |----------------------->|                         |
    |                        |                         |
    | 2. Canonical JWT       |                         |
    |  authSource=SaaSManaged|                         |
    |  companyId=company-123 |                         |
    |<-----------------------|                         |
    |                                                  |
    | 3. Bearer token ─────────────────────────────────>|
    |                                                  |
    |                        Gateway validates:        |
    |                        - JWT signature (HS256)   |
    |                        - authSource == tenant    |
    |                          configured mode         |
    |                          (SaaSManaged)           |
    |<──────────────────────────────────────────────────|
```

- The `authSource` claim is set to `"SaaSManaged"` by the platform IdP (or omitted — defaults to `"SaaSManaged"`)
- The `FederationProvider` field is `null` in the tenant configuration
- The `CanonicalIssuer` is the platform's own issuer URL

### Federated — Customer-Managed Identity Provider

The customer operates their own Identity Provider (e.g., Microsoft Entra ID, Okta, Auth0). The user authenticates with the customer's IdP first, and the platform IdP exchanges or validates that assertion before issuing the canonical JWT.

```
User (Browser)      Customer IdP         Platform IdP              MCP Gateway
    |               (e.g., Entra ID)         |                         |
    |                    |                   |                         |
    | 1. Login           |                   |                         |
    |  (corporate SSO)   |                   |                         |
    |------------------->|                   |                         |
    |                    |                   |                         |
    | 2. IdP assertion   |                   |                         |
    |  (SAML/OIDC token) |                   |                         |
    |<-------------------|                   |                         |
    |                                        |                         |
    | 3. Present customer IdP assertion      |                         |
    |--------------------------------------->|                         |
    |                                        |                         |
    | 4. Platform validates federation trust  |                         |
    |    and issues canonical JWT             |                         |
    |    authSource=Federated                |                         |
    |    companyId=company-federated         |                         |
    |<---------------------------------------|                         |
    |                                                                  |
    | 5. Bearer token ─────────────────────────────────────────────────>|
    |                                                                  |
    |                            Gateway validates:                    |
    |                            - JWT signature (HS256)               |
    |                            - authSource == tenant                |
    |                              configured mode (Federated)         |
    |                            - Issuer matches CanonicalIssuer      |
    |                            - TrustStatus is Ready                |
    |<──────────────────────────────────────────────────────────────────|
```

- The `authSource` claim is set to `"Federated"` by the platform IdP after validating the customer's assertion
- The `FederationProvider` field identifies the customer's IdP (e.g., `"entra-fabrikam"`) — stored as metadata for audit and configuration tracking
- The `CanonicalIssuer` is still the **platform's** issuer URL, not the customer's — the platform re-issues the token under its own authority
- The gateway **never contacts the customer's IdP directly** — all federation is handled upstream by the platform

### Key Design Principle: Single Auth Contract at the Gateway

Regardless of the upstream identity mode, the gateway always receives the same token format:

| Token property | SaaSManaged | Federated |
|---|---|---|
| `iss` | Platform issuer URL | Platform issuer URL (same) |
| `aud` | Gateway audience | Gateway audience (same) |
| `companyId` | Tenant ID | Tenant ID |
| `userId` | User ID | User ID |
| `authSource` | `"SaaSManaged"` | `"Federated"` |
| Signing algorithm | HS256 | HS256 (same) |
| Signing key | Platform symmetric key | Platform symmetric key (same) |

The gateway validates the `authSource` claim against the tenant's configured `Mode` to ensure a token issued through one authentication path cannot be used against a tenant configured for the other. Beyond this check, the processing pipeline is **identical** for both modes.

### Trust Status and Federation Readiness

Each tenant's identity configuration includes a `TrustStatus` that indicates whether the authentication path is operational:

| Status | Meaning | Gateway behavior |
|---|---|---|
| `Ready` | Identity configuration is valid and operational | Accepts traffic |
| `Misconfigured` | Federation trust relationship is broken or incomplete | Rejects with `authorization_denied` (HTTP 403) |
| `Disabled` | Identity is explicitly disabled by the platform | Rejects with `authorization_denied` (HTTP 403) |

For **SaaSManaged** tenants, `TrustStatus` is typically `Ready` unless the platform has explicitly disabled the tenant. For **Federated** tenants, `Misconfigured` indicates that the trust relationship between the platform and the customer's IdP has not been established correctly (e.g., missing metadata, certificate mismatch, expired federation agreement).

### Federated IdP Outage: Canonical Continuity

If a customer's Identity Provider becomes unavailable after the platform has already issued a valid canonical token:

- **Existing sessions continue** — The gateway honors the canonical JWT until it expires. The gateway's trust boundary is the token, not the upstream IdP session.
- **New sign-ins fail upstream** — Users cannot obtain new tokens because the platform IdP cannot validate the customer's assertion. This failure happens before the gateway is involved.
- **No gateway-side impact** — The gateway does not call the customer IdP and is unaware of its availability.

```
Customer IdP (DOWN)      Platform IdP              MCP Gateway
    |                        |                         |
    X  Unreachable           |                         |
    |                        |                         |
    |  New user login fails  |                         |
    |  at platform IdP       |                         |
    |  (cannot validate      |                         |
    |   federation assertion)|                         |
    |                        |                         |
    |          Existing user with valid token:          |
    |                        |                         |
    | Bearer <existing-jwt> ───────────────────────────>|
    |                        |   Token still valid     |
    |                        |   Session established   |
    |<──────────────────────────────────────────────────|
```

### Tenant Configuration Examples

**SaaSManaged tenant:**

```json
{
  "CompanyId": "company-123",
  "DisplayName": "Contoso",
  "Status": "Active",
  "AuthMode": "SaaSManaged",
  "TrustStatus": "Ready",
  "CanonicalIssuer": "https://auth.platform.example.com",
  "AllowedOrigins": ["https://claude.ai"]
}
```

**Federated tenant:**

```json
{
  "CompanyId": "company-federated",
  "DisplayName": "Fabrikam",
  "Status": "Active",
  "AuthMode": "Federated",
  "FederationProvider": "entra-fabrikam",
  "TrustStatus": "Ready",
  "CanonicalIssuer": "https://auth.platform.example.com",
  "AllowedOrigins": ["https://claude.ai"]
}
```

Note that both tenants share the same `CanonicalIssuer` — the platform issues all canonical tokens regardless of the upstream identity mode.

---

## Platform IdP: Using Microsoft Entra ID as the Authorization Server

The gateway is designed to validate canonical JWTs from any compliant issuer. This section describes how **Microsoft Entra ID** can serve as the Platform IdP — the Authorization Server that authenticates users, injects tenant claims, and issues the canonical tokens consumed by the gateway.

### Why Entra ID

Entra ID provides built-in support for the capabilities the Platform IdP requires:

| Requirement | Entra ID capability |
|---|---|
| OAuth 2.1 Authorization Server | Native OAuth 2.0 / OIDC endpoints with PKCE support |
| Custom claims (`companyId`, `userId`) | Custom claims provider (REST API) or claims mapping policy |
| Federation with customer IdPs | SAML/WS-Fed direct federation and OIDC federation with external providers |
| MFA and Conditional Access | Built-in, per-tenant Conditional Access policies |
| Token refresh and revocation | Refresh token grant, Continuous Access Evaluation (CAE) |
| MCP OAuth metadata | Discoverable via `/.well-known/openid-configuration` |

### Architecture: Entra ID as Platform IdP

```
                            ┌──────────────────────────────────┐
                            │      Microsoft Entra ID          │
                            │      (Authorization Server)      │
                            │                                  │
                            │  ┌────────────────────────────┐  │
                            │  │  App Registration:         │  │
                            │  │  "ClaudeConnector MCP Gateway"  │  │
                            │  │                            │  │
                            │  │  - Audience: api://        │  │
                            │  │    claud4data-mcp-gateway  │  │
                            │  │  - Custom claims provider  │  │
                            │  │    (token issuance event)  │  │
                            │  └────────────────────────────┘  │
                            │                                  │
                            │  ┌────────────────────────────┐  │
                            │  │  External IdP Federation:  │  │
                            │  │  - Fabrikam (Entra ID)     │  │
                            │  │  - Contoso (Okta SAML)     │  │
                            │  │  - Acme Corp (OIDC)        │  │
                            │  └────────────────────────────┘  │
                            └──────────┬───────────────────────┘
                                       │
                                       │ RS256-signed access token
                                       │ with companyId, userId claims
                                       │
                 ┌─────────────────────┐│┌───────────────────────┐
                 │                     │││                       │
Claude Code ─────┤  Bearer <token>  ───┘│└──>  MCP Gateway       │
                 │                      │     (Resource Server)  │
                 └──────────────────────┘     Validates RS256    │
                                              via JWKS endpoint  │
                                              ───────────────────┘
```

### Signing Algorithm: RS256 instead of HS256

Entra ID signs access tokens with **RS256** (asymmetric RSA signatures), not HS256. This is a difference from the current gateway implementation.

| Aspect | Current (HS256) | With Entra ID (RS256) |
|---|---|---|
| **Key type** | Shared symmetric secret (min 32 bytes) | RSA public/private key pair |
| **Signing** | Gateway and IdP share the same secret | Only Entra ID holds the private key |
| **Validation** | Gateway validates with the shared secret | Gateway validates with the public key from Entra ID's JWKS endpoint |
| **Key rotation** | Manual — must update gateway config and IdP simultaneously | Automatic — Entra ID rotates keys and publishes new public keys at its JWKS URI |
| **Security model** | If the shared secret leaks, anyone can forge tokens | If the private key is in Entra ID's HSM, tokens cannot be forged externally |

**Required gateway change**: The `JwtCanonicalTokenValidator` must be updated to support RS256 validation via a JWKS endpoint instead of (or in addition to) HS256 with a static symmetric key. The implementation change is:

```csharp
// Current: static symmetric key
_validationParameters = new TokenValidationParameters
{
    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
    ValidAlgorithms = [SecurityAlgorithms.HmacSha256]
};

// With Entra ID: JWKS-based asymmetric key discovery
_validationParameters = new TokenValidationParameters
{
    IssuerSigningKeyResolver = (token, securityToken, kid, parameters) =>
    {
        // Fetch keys from Entra ID's JWKS endpoint
        // https://login.microsoftonline.com/{tenantId}/discovery/v2.0/keys
        return jwksKeys;
    },
    ValidAlgorithms = [SecurityAlgorithms.RsaSha256]
};
```

Alternatively, the standard ASP.NET Core `AddJwtBearer` middleware with `Authority` set to the Entra ID tenant URL handles JWKS discovery, key rotation, and RS256 validation automatically.

### Custom Claims: Injecting `companyId` and `userId`

Entra ID does not emit `companyId` or `userId` claims by default. There are two approaches to inject them:

#### Option A: Custom Claims Provider (Recommended)

A **custom authentication extension** calls a REST API at token issuance time to fetch claims from an external system (e.g., the platform's tenant database).

```
User authenticates          Entra ID                  Claims Provider API       Tenant DB
    |                          |                           |                      |
    | 1. Login                 |                           |                      |
    |------------------------->|                           |                      |
    |                          |                           |                      |
    |  2. Token issuance event |                           |                      |
    |  (onTokenIssuanceStart)  |                           |                      |
    |                          |-------------------------->|                      |
    |                          |                           | 3. Lookup user       |
    |                          |                           |--------------------->|
    |                          |                           | 4. { companyId,      |
    |                          |                           |      userId,         |
    |                          |                           |      authSource }    |
    |                          |                           |<--------------------|
    |                          | 5. Custom claims response |                      |
    |                          |<--------------------------|                      |
    |                          |                           |                      |
    | 6. Access token with     |                           |                      |
    |    companyId, userId,    |                           |                      |
    |    authSource claims     |                           |                      |
    |<-------------------------|                           |                      |
```

The Claims Provider API is a lightweight Azure Function or App Service that:
1. Receives the `onTokenIssuanceStart` event from Entra ID with the authenticated user's object ID
2. Queries the platform's tenant database to resolve `companyId`, `userId`, scopes, and `authSource`
3. Returns the claims in the [expected response format](https://learn.microsoft.com/en-us/entra/identity-platform/custom-claims-provider-reference)

The claims mapping policy on the App Registration then maps these returned attributes into the access token as `companyId`, `userId`, and `authSource`.

#### Option B: Directory Extension Attributes

If tenant membership is stored in Entra ID itself (e.g., as custom directory extension attributes on user objects), a **claims mapping policy** can emit them directly without an external REST call. This is simpler but couples tenant data to the Entra ID directory.

### Federation: Customer IdPs via Entra ID

Entra ID supports both identity modes natively:

#### SaaSManaged

Users are created directly in the platform's Entra ID tenant. They authenticate with email + password, platform SSO, or MFA — all managed by Entra ID. The custom claims provider sets `authSource: "SaaSManaged"`.

#### Federated

Customer IdPs are configured as **external identity providers** in Entra ID:

| Customer IdP type | Entra ID federation method |
|---|---|
| Another Entra ID tenant (e.g., Fabrikam) | SAML/WS-Fed direct federation on a verified domain |
| Okta, Auth0, PingFederate | SAML/WS-Fed direct federation or OIDC federation |
| Google Workspace, custom OIDC | OIDC identity provider configuration |

When a federated user signs in:

1. Entra ID redirects to the customer's IdP
2. The customer IdP authenticates the user and returns a SAML assertion or OIDC token
3. Entra ID validates the federation trust and creates or matches a guest/external user
4. The custom claims provider resolves `companyId` and sets `authSource: "Federated"`
5. Entra ID issues the canonical access token with all required claims

The gateway sees the same token format regardless of whether the user signed in directly or via federation — the only difference is the `authSource` claim value.

### Canonical Issuer Value

With Entra ID, the `CanonicalIssuer` in tenant configuration maps to the Entra ID token issuer URL:

```
https://login.microsoftonline.com/{tenant-id}/v2.0
```

All tenants (SaaSManaged and Federated) share this issuer because the platform's Entra ID tenant issues all tokens, even for federated users.

### End-to-End Flow with Entra ID

```
Claude Code           APIM (optional)       Entra ID                Claims API       MCP Gateway
    |                      |                    |                       |                  |
    | 1. POST /mcp         |                    |                       |                  |
    |--------------------->|                    |                       |                  |
    | 2. 401 + metadata    |                    |                       |                  |
    |<---------------------|                    |                       |                  |
    |                                           |                       |                  |
    | 3. OAuth discovery                        |                       |                  |
    |------------------------------------------>|                       |                  |
    |                                           |                       |                  |
    | 4. Browser auth (PKCE)                    |                       |                  |
    |=========================================>|                       |                  |
    |   (Entra ID login page or federated IdP  |                       |                  |
    |    redirect for Federated tenants)        |                       |                  |
    |                                           |                       |                  |
    |                                           | 5. onTokenIssuance    |                  |
    |                                           |    Start event        |                  |
    |                                           |---------------------->|                  |
    |                                           | 6. { companyId,       |                  |
    |                                           |      userId,          |                  |
    |                                           |      authSource }     |                  |
    |                                           |<----------------------|                  |
    |                                           |                       |                  |
    | 7. Access token (RS256)                   |                       |                  |
    |    + refresh token                        |                       |                  |
    |<==========================================|                       |                  |
    |                                           |                       |                  |
    | 8. POST /mcp                              |                       |                  |
    | Authorization: Bearer <token>             |                       |                  |
    |--------------------->|------------------------------------------->|                  |
    |                      |                    |                       |  9. Validate RS256|
    |                      |                    |                       |     via JWKS      |
    |                      |                    |                       |  10. Extract      |
    |                      |                    |                       |      claims       |
    |                      |                    |                       |  11. Tenant       |
    |                      |                    |                       |      resolution   |
    | 12. JSON-RPC response|                    |                       |                  |
    |<---------------------|<------------------------------------------|                  |
```

### Configuration with Entra ID

| Setting | Current value | With Entra ID |
|---|---|---|
| `Authentication:Issuer` | `https://auth.claud4data.local` | `https://login.microsoftonline.com/{tenant-id}/v2.0` |
| `Authentication:Audience` | `claud4data-mcp-gateway` | `api://claud4data-mcp-gateway` (App Registration Application ID URI) |
| `Authentication:SigningKey` | Static HS256 secret | Removed — replaced by JWKS endpoint discovery |
| `Authentication:MetadataAddress` | N/A (new) | `https://login.microsoftonline.com/{tenant-id}/v2.0/.well-known/openid-configuration` |
| Tenant `CanonicalIssuer` | `https://auth.claud4data.local` | `https://login.microsoftonline.com/{tenant-id}/v2.0` |

### Summary: What Changes, What Stays the Same

| Component | Change required |
|---|---|
| **JwtCanonicalTokenValidator** | Update to support RS256 via JWKS discovery instead of HS256 static key. Consider supporting both algorithms during migration. |
| **CanonicalAccessToken** | No change — claims extraction logic is algorithm-agnostic |
| **EstablishSessionHandler** | No change — session pipeline is IdP-agnostic |
| **EvaluateTenantIdentityConfigurationHandler** | No change — `authSource` matching works the same |
| **TenantIdentityConfiguration** | No change — `FederationProvider` already supports arbitrary IdP identifiers |
| **Health probes** | Update `TokenMetadataHealthCheck` to verify JWKS endpoint reachability instead of static key presence |
| **Kubernetes secrets** | Remove `authentication-signing-key`. Add `authentication-metadata-address` to ConfigMap. |
| **APIM policies** | Update `validate-jwt` to use `openid-config` URL pointing to Entra ID |
| **Claims Provider API** | New component — Azure Function that maps Entra users to `companyId`/`userId` |

Sources:
- [Customize app JWT claims](https://learn.microsoft.com/en-us/entra/identity-platform/jwt-claims-customization)
- [Custom claims provider overview](https://learn.microsoft.com/en-us/entra/identity-platform/custom-claims-provider-overview)
- [Configure a custom claims provider for token issuance](https://learn.microsoft.com/en-us/entra/identity-platform/custom-extension-tokenissuancestart-configuration)
- [Add a SAML/WS-Fed identity provider for federation](https://learn.microsoft.com/en-us/entra/external-id/direct-federation)
- [Architectural approaches for identity in multitenant solutions](https://learn.microsoft.com/en-us/azure/architecture/guide/multitenant/approaches/identity)
- [Access tokens in the Microsoft identity platform](https://learn.microsoft.com/en-us/entra/identity-platform/access-tokens)

---

## Overview

The ClaudeConnector MCP Gateway is a multi-tenant remote MCP server deployed on AKS. It exposes a single `POST /mcp` endpoint using **MCP Streamable HTTP in stateless mode**, meaning every request is independently authenticated — there is no server-side session affinity or persistent state.

Once Claude Code has obtained a token through the OAuth flow described above, every JSON-RPC request (`initialize`, `tools/list`, `tools/call`) carries that token in the `Authorization` header. The gateway validates the token, resolves the tenant, evaluates identity trust, and establishes a per-request session before routing to MCP protocol handling.

```
Claude Code                          Platform IdP                     MCP Gateway
    |                                     |                               |
    |  (OAuth 2.1 flow — see above)       |                               |
    |<----------------------------------->|                               |
    |  access_token obtained              |                               |
    |                                                                     |
    |  1. POST /mcp (Authorization: Bearer <jwt>)                        |
    |-------------------------------------------------------------------->|
    |                                     |   2. Validate JWT signature   |
    |                                     |   3. Extract canonical claims |
    |                                     |   4. Resolve tenant           |
    |                                     |   5. Evaluate identity config |
    |                                     |   6. Create session           |
    |                                     |   7. MCP protocol handling    |
    |  8. JSON-RPC response                                               |
    |<--------------------------------------------------------------------|
```

## Request Headers

| Header | Required | Description |
|---|---|---|
| `Authorization: Bearer <jwt>` | Yes | Platform-issued canonical JWT token |
| `Accept` | Recommended | `application/json, text/event-stream` |
| `X-Client-Id` | No | Connector identifier for audit/telemetry (max 256 chars). Falls back to `clientInfo.name` from MCP `initialize` request body |
| `X-Correlation-Id` | No | Trace correlation ID (max 128 chars, alphanumeric + `-_.:` only). Auto-generated if absent |
| `Origin` | No | Validated against tenant-specific allowed origins when present |
| `Content-Type` | Yes | `application/json` |

## Step-by-Step Walkthrough

### Step 1 — Token Presentation

Claude Code sends every MCP request as an HTTP POST to `/mcp` with the platform-issued JWT in the `Authorization` header:

```http
POST /mcp HTTP/1.1
Host: gateway.example.com
Authorization: Bearer eyJhbGciOiJIUzI1NiIs...
Accept: application/json, text/event-stream
Content-Type: application/json
X-Client-Id: claude-code-remote
X-Correlation-Id: req-abc-123

{
  "jsonrpc": "2.0",
  "id": 1,
  "method": "initialize",
  "params": {
    "protocolVersion": "2025-03-26",
    "capabilities": {},
    "clientInfo": {
      "name": "claude-code-remote",
      "version": "1.0.0"
    }
  }
}
```

The token is **not** obtained from the gateway itself. The platform identity provider (IdP) issues the canonical JWT before the connector connects. The gateway only validates tokens — it never issues them.

### Step 2 — Gateway Readiness Check

Before processing any `/mcp` request, the session middleware checks the gateway's health snapshot:

- Token validation metadata available
- Tenant configuration service reachable
- Entitlement/authorization service reachable
- Configuration and secrets loaded

If the gateway is not ready, the request is immediately rejected with **HTTP 503**:

```json
{
  "error": {
    "code": "service_unavailable",
    "message": "Gateway is not ready to accept protected traffic."
  }
}
```

### Step 3 — JWT Validation

The `JwtCanonicalTokenValidator` validates the bearer token using `System.IdentityModel.Tokens.Jwt`:

1. **Strip prefix** — Remove `Bearer ` prefix if present
2. **Validate signature** — HS256 symmetric key (minimum 32 bytes, configured at startup)
3. **Validate issuer** — Must match `Authentication:Issuer`
4. **Validate audience** — Must match `Authentication:Audience`
5. **Validate lifetime** — Token must not be expired (configurable clock skew, default 60s)
6. **Enforce algorithm** — Only `HS256` is accepted; tokens signed with other algorithms are rejected

If validation fails, the gateway returns **HTTP 401**:

```json
{
  "error": {
    "code": "authentication_failed",
    "message": "Authentication failed. Reauthenticate and retry."
  }
}
```

Security properties:
- The signing key and its minimum length are validated at startup — misconfiguration prevents the service from starting
- The validated `ClaimsPrincipal` and `SecurityToken` from the framework are used directly — the token is never re-parsed after validation
- Algorithm restriction to HS256 prevents algorithm-confusion attacks

### Step 4 — Canonical Claims Extraction

After signature validation, the gateway extracts trusted claims from the JWT payload into a `CanonicalAccessToken`:

**Required claims** (missing any of these results in rejection):

| Claim | Purpose |
|---|---|
| `companyId` | Tenant identifier — drives all tenant isolation |
| `userId` | User identifier within the tenant |
| `iss` | Token issuer — must match platform configuration |
| `aud` | Token audience — must match gateway configuration |
| `sub` | Subject identifier |
| `jti` | Unique token ID — for audit and replay detection |
| `exp` | Expiration timestamp (Unix seconds) |
| `iat` | Issued-at timestamp (Unix seconds) |

**Optional claims:**

| Claim | Default | Purpose |
|---|---|---|
| `scope` or `scp` | Empty | Space-separated scopes — controls capability access |
| `role`, `roles` | Empty | User roles |
| `authSource` | `SaaSManaged` | Identity mode — `SaaSManaged` (platform-managed) or `Federated` (customer IdP). Must match tenant configuration. See **Identity Modes** section. |

If `companyId` or `userId` is missing, the error is **`tenant_context_invalid`** (HTTP 403) rather than `authentication_failed`, because the token itself may be valid but lacks the claims needed for tenant isolation.

### Step 5 — Tenant Resolution

The gateway looks up the tenant configuration using the `companyId` from the validated token:

1. **Tenant lookup** — Query tenant configuration service by `companyId`
2. **Existence check** — If the tenant is not found, return `tenant_context_invalid` (HTTP 403)
3. **Status check** — The tenant must be in `Active` status

Rejected tenant statuses:

| Status | Meaning |
|---|---|
| `Suspended` | Temporarily disabled by admin |
| `Deleted` | Permanently removed |
| `PendingOnboarding` | Not yet provisioned |

Non-active tenants receive `authorization_denied` (HTTP 403) with a message indicating the status.

### Step 6 — Origin Validation

If the request includes an `Origin` header and the tenant has configured allowed origins:

- The origin must appear in the tenant's `AllowedOrigins` list (case-insensitive comparison)
- If the list is empty, all origins are permitted
- Rejected origins receive `authorization_denied` (HTTP 403)

This protects against unauthorized browser-based or connector environments making requests on behalf of a tenant.

### Step 7 — Identity Configuration Evaluation

The gateway evaluates the tenant's identity configuration to verify trust alignment (see **Identity Modes: SaaSManaged vs Federated** above for full context on these modes):

1. **Configuration lookup** — Load `TenantIdentityConfiguration` for the `companyId`
2. **Trust status** — Must be `Ready` (not `Misconfigured` or `Disabled`). A `Misconfigured` status typically indicates a broken federation trust for Federated tenants.
3. **Issuer match** — The token's `iss` claim must match the tenant's `CanonicalIssuer` (case-insensitive). Both SaaSManaged and Federated tenants use the platform's issuer — the customer IdP issuer is never seen by the gateway.
4. **Auth source match** — The token's `authSource` claim must match the tenant's configured identity mode:
   - `SaaSManaged` — User authenticated directly with the platform IdP
   - `Federated` — User authenticated with the customer's IdP, and the platform validated the federation assertion before issuing the canonical token

This prevents tokens issued through one authentication path from being replayed against a tenant configured for the other. For example, a SaaSManaged token cannot be used against a Federated tenant, even if the `companyId` and `userId` claims match.

### Step 8 — Session Creation

Once all checks pass, the gateway creates a per-request `McpSession`:

```
McpSession
  SessionId:        <new GUID>
  TenantContext:    { CompanyId, UserId, Roles, Scopes, AuthSource, CorrelationId }
  UserIdentity:     { UserId, CompanyId, Subject, Roles, Scopes, AuthSource, TokenId }
  ClientId:         "claude-code-remote" (from X-Client-Id or clientInfo.name)
  Transport:        "streamable-http"
  State:            Active
  OpenedAtUtc:      <current UTC>
  LastActivityUtc:  <current UTC>
  CorrelationId:    <from header or auto-generated>
```

An audit event `TokenValidated` is emitted with tenant-safe identifiers (companyId, userId, sessionId, authSource, authMode, trustStatus). No secrets or raw tokens are logged.

The session is stored in the HTTP context and made available to MCP tool handlers via dependency injection.

### Step 9 — MCP Protocol Handling

With the session established, the request proceeds to the MCP SDK pipeline:

#### Tool Discovery (`tools/list`)

1. The SDK returns all registered tools from attributed classes
2. The gateway filters the list to only capabilities the tenant is entitled to:
   - Capability must be `Enabled` for the tenant
   - User must have all `RequiredScopes` for the capability
3. If no capabilities match, the response is still successful with an `emptyReason`:
   - `no_entitlement` — Tenant/user lacks authorization
   - `no_configured_capabilities` — No capabilities configured

#### Tool Invocation (`tools/call`)

Each invocation is evaluated against five gates:

1. **Token trust** — Already verified in session establishment
2. **Tenant lifecycle state** — Already verified (Active)
3. **Capability entitlement** — Capability must exist and be enabled for the tenant
4. **User authorization** — User must have all required scopes for the capability
5. **Rate limiting** — Per-tenant concurrency limit enforced via semaphore

Failure at gates 3-4 returns `authorization_denied` (HTTP 403). Rate limit exceeded returns `capability_unavailable` (HTTP 429).

## JWT Token Structure

Example JWT payload with all required and optional claims:

```json
{
  "iss": "https://auth.platform.example.com",
  "aud": "claud4data-mcp-gateway",
  "sub": "user-abc-123",
  "jti": "550e8400-e29b-41d4-a716-446655440000",
  "iat": 1713100800,
  "exp": 1713104400,
  "companyId": "company-xyz-789",
  "userId": "user-abc-123",
  "scope": "read:tools write:tools",
  "roles": ["operator"],
  "authSource": "SaaSManaged"
}
```

The token must be signed with **HS256** using the platform's symmetric signing key (minimum 32 bytes).

## Stateless Session Model

The gateway operates in **stateless MCP mode**:

- Every HTTP request re-establishes the authenticated session from scratch
- No `MCP-Session-Id` header is issued or required
- No server-side session store or sticky session affinity
- Horizontal scaling across AKS replicas requires no coordination for session state
- Loss of the customer-managed IdP after canonical token issuance does not invalidate existing tokens — sessions remain valid until token expiry

This means Claude Code remote connectors must include a valid `Authorization: Bearer <jwt>` on **every** request, including `initialize`, `tools/list`, and `tools/call`.

## Error Reference

| Category | HTTP Status | When | Client Action |
|---|---|---|---|
| `authentication_failed` | 401 | Invalid, missing, expired, or non-HS256 token | Reauthenticate with the platform IdP |
| `tenant_context_invalid` | 403 | Missing `companyId`/`userId`, unknown tenant, issuer mismatch | Reauthenticate or contact admin |
| `authorization_denied` | 403 | Tenant suspended/deleted, origin blocked, scope insufficient | Contact admin |
| `capability_unavailable` | 429/503 | Capability disabled or rate limit exceeded | Retry later |
| `service_unavailable` | 503 | Gateway not ready, dependency outage | Retry later |
| `validation_failed` | 400 | Malformed JSON-RPC request | Correct request and retry |

Error responses never expose secrets, stack traces, raw tokens, or cross-tenant data.

## Middleware Pipeline Order

The full middleware pipeline for every request:

```
Request
  |
  v
[1] SecurityHeadersMiddleware    — Sets X-Content-Type-Options, X-Frame-Options, CSP, HSTS, etc.
  |
  v
[2] CorrelationMiddleware        — Validates/generates X-Correlation-Id
  |
  v
[3] McpGatewaySessionMiddleware  — Full auth pipeline (Steps 2-8 above) for /mcp paths
  |
  v
[4] ExceptionHandler             — Catches unhandled errors
  |
  v
[5] MCP SDK / Endpoint routing   — MCP protocol handling (Step 9) or health endpoints
```

Non-`/mcp` paths (health probes, root info endpoint) pass through the session middleware without authentication.

## Security Invariants

- **Tenant isolation** — Tenant context is derived exclusively from JWT claims. Route values, headers, and request bodies cannot override the authenticated tenant identity.
- **Fail closed** — If any dependency required for trust evaluation is unavailable, the gateway rejects protected traffic rather than degrading to unauthenticated access.
- **No secret exposure** — Probe endpoints, error responses, and telemetry never include secrets, raw tokens, or cross-tenant data.
- **Algorithm pinning** — Only HS256 is accepted. Algorithm confusion via `alg: none` or RSA/ECDSA substitution is prevented.
- **Startup validation** — Missing or weak signing keys, issuers, and audiences cause the service to fail at startup, not at first request.

## Azure Integration: Current Implementation

The gateway runs on Azure Kubernetes Service (AKS) and integrates with two Azure services for credential and secret management. These integrations are part of the authentication workflow because they supply the configuration the gateway needs to validate tokens.

### Workload Identity and DefaultAzureCredential

The gateway authenticates to Azure services using **Microsoft Entra workload identity** via `DefaultAzureCredential`. No client secrets or connection strings are stored in the container image or environment variables for Azure resource access.

The credential chain works as follows:

1. The AKS cluster has a **managed identity** bound to the gateway's Kubernetes `ServiceAccount` (`claud4data-mcp-gateway`)
2. At startup, the Azure SDK's `DefaultAzureCredential` detects the workload identity token projected into the pod
3. This federated token is exchanged for an Azure access token, used to authenticate to Key Vault and other Azure services

```
AKS Pod                          Entra ID                    Azure Key Vault
  |                                  |                            |
  | 1. Projected service account     |                            |
  |    token (federated credential)  |                            |
  |--------------------------------->|                            |
  | 2. Azure access token            |                            |
  |<---------------------------------|                            |
  |                                                               |
  | 3. GET secret (Authentication:SigningKey, etc.)               |
  |-------------------------------------------------------------->|
  | 4. Secret value                                               |
  |<--------------------------------------------------------------|
```

No Azure credentials are configured in `appsettings.json`, environment variables, or Kubernetes secrets for this path. The only configuration required is the Key Vault URI:

```yaml
# deploy/aks/base/deployment.yaml
- name: Azure__KeyVaultUri
  valueFrom:
    configMapKeyRef:
      name: claud4data-mcp-gateway-config
      key: key-vault-uri
```

### Azure Key Vault for Secret Management

The gateway uses Azure Key Vault to retrieve sensitive authentication configuration at startup:

| Secret | Purpose |
|---|---|
| `Authentication:SigningKey` | HS256 symmetric key for JWT validation (min 32 bytes) |
| `Authentication:Issuer` | Trusted token issuer URL |
| `Authentication:Audience` | Expected audience claim |

In the current AKS deployment, these values are sourced from Kubernetes `Secret` objects (`claud4data-mcp-gateway-secrets`), which are themselves populated from Key Vault via external secret synchronization or CSI driver. The `SecretClient` registered via `AddAzureClients` provides a fallback or direct-access path when Key Vault URI is configured.

The gateway validates all authentication configuration at startup. If any required value is missing or invalid (e.g., signing key shorter than 32 bytes), the process fails immediately — before accepting any traffic.

### AKS Deployment Security Context

The deployment manifest enforces a hardened security posture at the Kubernetes level:

| Setting | Value | Purpose |
|---|---|---|
| `runAsNonRoot` | `true` | Prevent root execution |
| `runAsUser` / `runAsGroup` | `1654` | Dedicated non-root UID/GID |
| `readOnlyRootFilesystem` | `true` | Prevent runtime filesystem writes |
| `allowPrivilegeEscalation` | `false` | Block setuid/setgid |
| `capabilities.drop` | `ALL` | Drop all Linux capabilities |
| `seccompProfile.type` | `RuntimeDefault` | Restrict system calls |
| `terminationGracePeriodSeconds` | `30` | Allow graceful drain on SIGTERM |

Health probes ensure AKS does not route traffic to unhealthy pods:

| Probe | Path | Behavior |
|---|---|---|
| **Startup** | `/health/startup` | Blocks traffic until initialization completes (30 retries, 2s interval) |
| **Readiness** | `/health/ready` | Removes pod from service if dependencies are unavailable |
| **Liveness** | `/health/live` | Restarts pod if the process is unresponsive |

### How Azure Integration Fits the Auth Workflow

```
                     Startup                                    Request Time
                     -------                                    ------------
Key Vault ──secret──> Gateway config                            
                      (SigningKey, Issuer, Audience)             
                           |                                    
                           v                                    
                      JwtCanonicalTokenValidator                Claude Code
                      (configured once at startup)              ──Bearer JWT──> Gateway
                                                                                  |
                                                                           Validate with
                                                                           startup config
                                                                                  |
                                                                             Session
```

Azure services are only involved at **startup** (secret retrieval) and **infrastructure** (workload identity for pod authentication). At **request time**, the gateway validates JWTs using in-memory configuration loaded during startup — no Azure service calls are made on the hot path.

---

## Proposed Architecture: Azure API Management (APIM) as Public Ingress

The current deployment exposes the gateway as a Kubernetes `ClusterIP` service with no ingress controller or API management layer. For production, Azure API Management can serve as the public-facing entry point, handling cross-cutting concerns before traffic reaches the gateway pods.

### Why APIM

| Concern | Without APIM | With APIM |
|---|---|---|
| **TLS termination** | Handled by ingress controller or gateway | APIM terminates TLS at the edge |
| **OAuth 2.1 metadata** | Gateway must implement RFC 9728 / RFC 8414 endpoints itself | APIM serves Protected Resource Metadata and proxies to the Authorization Server |
| **Rate limiting** | In-memory per-pod semaphore (no cross-replica coordination) | Global rate limiting with subscription keys or token-based quotas |
| **WAF / DDoS** | No protection | APIM + Azure Front Door provide L7 WAF and DDoS mitigation |
| **API versioning** | Application-level routing | APIM revisions and version sets |
| **Analytics** | Application-level telemetry only | Built-in Azure Monitor analytics, request logging, and diagnostics |
| **Client management** | No subscription model | APIM subscriptions, products, and developer portal |

### Proposed Request Flow with APIM

```
Claude Code         Azure Front Door       APIM                 AKS (Gateway Pod)
    |                (optional WAF)          |                        |
    |                     |                  |                        |
    | 1. POST /mcp        |                  |                        |
    | (no token)          |                  |                        |
    |-------------------->|----------------->|                        |
    |                     |                  |                        |
    | 2. 401 + WWW-Authenticate              |                        |
    |    resource_metadata=                  |                        |
    |    https://apim.example.com/.well-known/oauth-protected-resource
    |<--------------------|<-----------------|                        |
    |                     |                  |                        |
    | 3. OAuth 2.1 flow   |                  |                        |
    |    (metadata discovery, PKCE,          |                        |
    |     browser auth, token exchange)      |                        |
    |<======================================>| (Authorization Server) |
    |                     |                  |                        |
    | 4. POST /mcp        |                  |                        |
    | Authorization:      |                  |                        |
    |   Bearer <token>    |                  |                        |
    |-------------------->|----------------->|                        |
    |                     |  5. APIM policy: |                        |
    |                     |  - validate-jwt  |                        |
    |                     |  - rate-limit    |                        |
    |                     |  - set-header    |                        |
    |                     |  - cors          |                        |
    |                     |                  | 6. Forward to backend  |
    |                     |                  |  (validated token +    |
    |                     |                  |   APIM headers)        |
    |                     |                  |----------------------->|
    |                     |                  |                        |
    |                     |                  |  7. Gateway validates  |
    |                     |                  |     canonical JWT      |
    |                     |                  |     (defense in depth) |
    |                     |                  |                        |
    |                     |                  |  8. JSON-RPC response  |
    |                     |                  |<-----------------------|
    | 9. Response         |                  |                        |
    |<--------------------|<-----------------|                        |
```

### APIM Responsibilities

#### OAuth 2.1 Metadata Hosting

APIM serves the metadata endpoints that Claude Code needs for token discovery:

- `/.well-known/oauth-protected-resource` (RFC 9728) — Declares the resource identifier and trusted Authorization Server(s)
- APIM can proxy `/.well-known/oauth-authorization-server` requests to the platform Authorization Server, or serve cached metadata directly

This removes the need for the gateway application to implement the MCP authorization metadata endpoints.

#### Inbound Policy: JWT Pre-Validation

APIM's `validate-jwt` inbound policy performs a first-pass token check at the edge before the request reaches the AKS cluster:

```xml
<inbound>
    <validate-jwt header-name="Authorization" require-scheme="Bearer"
                  failed-validation-httpcode="401"
                  failed-validation-error-message="Authentication failed.">
        <openid-config url="https://auth.platform.example.com/.well-known/openid-configuration" />
        <required-claims>
            <claim name="aud" match="all">
                <value>claud4data-mcp-gateway</value>
            </claim>
            <claim name="companyId" match="any" />
            <claim name="userId" match="any" />
        </required-claims>
    </validate-jwt>
</inbound>
```

The gateway still performs its own full validation (signature, claims extraction, tenant resolution, identity evaluation) as **defense in depth** — APIM rejection is an optimization that blocks clearly invalid requests before they consume pod resources.

#### Inbound Policy: Rate Limiting and Quotas

APIM provides global rate limiting that works across all gateway replicas:

```xml
<inbound>
    <!-- Per-tenant rate limit using companyId from JWT -->
    <rate-limit-by-key calls="100" renewal-period="60"
                       counter-key="@(context.Request.Headers
                           .GetValueOrDefault("Authorization",""))" />
</inbound>
```

This complements the gateway's per-pod in-memory rate limiter (`InMemoryTenantRateLimiter`) with a globally coordinated limit.

#### Inbound Policy: CORS

APIM handles CORS preflight at the edge, so the gateway does not need to process `OPTIONS` requests:

```xml
<cors allow-credentials="true">
    <allowed-origins>
        <origin>https://claude.ai</origin>
    </allowed-origins>
    <allowed-methods preflight-result-max-age="300">
        <method>POST</method>
    </allowed-methods>
    <allowed-headers>
        <header>Authorization</header>
        <header>Content-Type</header>
        <header>Accept</header>
        <header>X-Client-Id</header>
        <header>X-Correlation-Id</header>
    </allowed-headers>
</cors>
```

#### Forwarded Headers

APIM injects headers that the gateway can use for telemetry and audit:

| Header | Value | Purpose |
|---|---|---|
| `X-Forwarded-For` | Client IP | Original caller IP for audit logs |
| `X-Forwarded-Host` | APIM hostname | Public hostname for correlation |
| `Ocp-Apim-Subscription-Key` | Subscription ID | Identifies the APIM subscription (if used) |
| `Ocp-Apim-Trace` | Trace flag | APIM diagnostics (non-production) |

### Defense in Depth: Dual Validation

With APIM in the architecture, JWT validation happens **twice**:

1. **APIM (edge)** — Fast rejection of missing, expired, or structurally invalid tokens using `validate-jwt` policy. Protects the AKS cluster from unauthenticated load.
2. **Gateway (application)** — Full canonical validation including HS256 signature verification, claims extraction, tenant resolution, identity configuration evaluation, and session establishment. This is the authoritative trust boundary.

The gateway **must not** trust APIM's validation alone because:
- APIM policies can be misconfigured independently of the application
- The gateway enforces tenant-specific rules (tenant status, origin allowlist, identity mode) that APIM cannot evaluate
- The gateway creates the `McpSession` and `TenantContext` that downstream handlers depend on

### Network Topology

```
Internet ──> Azure Front Door (optional, WAF + DDoS)
                 |
                 v
             Azure APIM (public IP, TLS termination, policies)
                 |
                 v
             AKS Internal Load Balancer
                 |
                 v
             ClusterIP Service (claud4data-mcp-gateway)
                 |
                 v
             Gateway Pods (port 8080, HTTP only internally)
```

- The gateway pods listen on **HTTP 8080** only — TLS is terminated at APIM or Front Door
- The AKS service remains `ClusterIP` — no public exposure from the cluster itself
- APIM connects to AKS via **private endpoint** or **VNET integration** to keep backend traffic off the public internet

### Configuration Changes for APIM Integration

The gateway application requires no code changes to work behind APIM. The following configuration adjustments are needed:

| Setting | Current | With APIM |
|---|---|---|
| `Gateway:AllowedOrigins` | Validated by gateway | Can be offloaded to APIM CORS policy, or kept as defense in depth |
| `ForwardedHeaders` middleware | Not configured | Should be added to trust `X-Forwarded-For` / `X-Forwarded-Host` from APIM |
| Kestrel `MaxRequestBodySize` | 1 MB | APIM can enforce its own body size limit as an additional layer |
| Health probes | AKS probes hit pod directly | APIM health probe can target the AKS service `/health/ready` endpoint |
