# Research: Initial Production MCP Gateway

## Decision 1: Build the gateway on .NET 10 LTS with explicit Clean Architecture projects

- **Decision**: Use C# 13 on .NET 10 LTS and organize implementation as separate Domain,
  Application, Infrastructure, and Host projects.
- **Rationale**: Constitution v1.1.0 requires C# on a supported .NET LTS release and explicit clean
  architecture boundaries. .NET 10 is the current LTS and gives the longest support window for a
  new production service.
- **Alternatives considered**:
  - **.NET 8 LTS**: still supported, but shorter runway for a brand-new service.
  - **Single-project service**: rejected because tenant, auth, and transport concerns would blur
    business boundaries and make testing/governance enforcement weaker.

## Decision 2: Use the official ASP.NET Core MCP transport in stateless streamable HTTP mode

- **Decision**: Use `ModelContextProtocol.AspNetCore` with `WithHttpTransport(options =>
  options.Stateless = true)` and `app.MapMcp("/mcp")`.
- **Rationale**: Remote/public connector usage requires a hosted HTTP transport, and the gateway is
  explicitly intended to run as a stateless AKS workload. Stateless MCP transport removes session
  affinity concerns and fits the feature's Docker-first, horizontally scalable deployment model.
- **Alternatives considered**:
  - **stdio only**: unsuitable for remote/public connectors and AKS-hosted multi-tenant access.
  - **Stateful MCP sessions**: workable, but a poorer fit for load-balanced AKS hosting when the
    service does not need server-initiated conversational state.

## Decision 3: Implement tools with attributed tool classes

- **Decision**: Expose tools via Host-layer classes marked with `McpServerToolTypeAttribute`, with
  individual tool methods marked using `McpServerToolAttribute`, and register them with
  `WithToolsFromAssembly(...)` or explicit typed registration.
- **Rationale**: This follows the SDK's intended authoring model, reduces hand-rolled protocol
  plumbing, keeps tool metadata near implementation, and matches the user's requested design
  direction.
- **Alternatives considered**:
  - **Custom `ListToolsHandler` + `CallToolHandler` only**: rejected because it bypasses the SDK's
    canonical tool registration model and duplicates protocol responsibilities.
  - **Manual JSON-RPC endpoint**: rejected because it is harder to maintain and less aligned with the
    official MCP SDK.

## Decision 4: Preserve tenant-filtered discovery even with attributed tools

- **Decision**: Keep a tenant-aware discovery policy that filters the registered attributed tools so
  only tenant-entitled capabilities are advertised, while actual execution flows through the
  attributed tool methods.
- **Rationale**: Pure auto-registration would expose unauthorized tools in `tools/list`, violating
  FR-006 and the constitution's UX/security rules. Filtering discovery preserves the SDK tool model
  without weakening tenant isolation.
- **Alternatives considered**:
  - **Advertise all tools and deny only at invocation**: rejected because unauthorized tools would be
    visible to clients.
  - **Dynamic per-tenant runtime tool registration**: rejected for initial delivery because it adds
    complexity and weakens startup determinism.

## Decision 5: Trust only the platform-issued canonical JWT at the MCP edge

- **Decision**: The gateway accepts only a normalized platform-issued JWT and derives tenant/user
  context only from trusted `companyId` and `userId` claims.
- **Rationale**: The spec and constitution both require claim-derived tenant context and explicitly
  forbid trusting arbitrary tenant IdP tokens at the MCP boundary. This keeps federation complexity
  in the upstream platform trust layer and gives the MCP service a single auth contract.
- **Alternatives considered**:
  - **Accept tenant IdP tokens directly**: rejected because it expands the attack surface and breaks
    the canonical-token rule.
  - **Allow route/body tenant override**: rejected because it conflicts with tenant-safe delivery
    and creates cross-tenant ambiguity risk.

## Decision 6: Derive connector identity from MCP initialize metadata and request context, not tenant-selected values

- **Decision**: Resolve the user and tenant only from the canonical token. Use MCP `initialize`
  metadata (for example `clientInfo`) and HTTP request context only as auxiliary client identification
  for audit, throttling, and diagnostics.
- **Rationale**: The constitution forbids route/body/header overrides of tenant identity, but the
  MCP transport still needs stable client metadata for observability and connector-safe behavior.
- **Alternatives considered**:
  - **Require custom client headers for identity**: rejected because standard MCP clients will
    provide initialize metadata, not service-specific headers.
  - **Treat tool arguments as identity input**: rejected because it creates tenant ambiguity.

## Decision 7: Use Azure-native operations with workload identity, externalized config, and OpenTelemetry

- **Decision**: Deploy as a Linux Docker image on AKS; use Microsoft Entra workload identity for
  Azure resource access, Key Vault-backed secret retrieval, structured logs, traces, metrics, and
  explicit startup/liveness/readiness probes.
- **Rationale**: The platform target is AKS, and Azure guidance supports workload identity with
  `DefaultAzureCredential`/`WorkloadIdentityCredential` for secure secret access. Constitution v1.1.0
  also requires Docker-first AKS delivery, health signals, and safe telemetry.
- **Alternatives considered**:
  - **Embedded secrets or static connection strings**: prohibited by the constitution.
  - **VM or App Service-first deployment**: rejected because AKS is the stated production target.

## Decision 8: Treat tenant-safe behavior and MCP protocol correctness as release gates

- **Decision**: Define fail-first unit tests for tenant/auth rules, MCP contract tests for discovery
  and invocation behavior, integration tests for token validation and downstream dependencies,
  protocol-shape tests for `initialize` and HTTP negotiation, plus performance tests for
  connection/discovery/invocation latency and restart readiness.
- **Rationale**: Constitution v1.1.0 makes testing a release gate and requires evidence across
  domain, contract, integration, and performance behavior.
- **Alternatives considered**:
  - **Integration tests only**: too slow and weak at isolating domain policy regressions.
  - **Manual protocol validation**: insufficient for release gating in a public multi-tenant service.

## Decision 9: Keep empty discovery successful and make the empty reason explicit

- **Decision**: When discovery returns zero capabilities, return a successful discovery response with
  an empty capability list plus explicit reason metadata that distinguishes `no_entitlement` from
  `no_configured_capabilities`.
- **Rationale**: This preserves normal MCP discovery semantics for machine clients while satisfying
  the spec's UX requirement for an actionable explanation.
- **Alternatives considered**:
  - **Return an error for both cases**: rejected because the request itself remains valid and the
    result is still a legitimate discovery outcome.
  - **Return a generic empty result**: rejected because clients/operators would lose the distinction
    required for supportability.

## Decision 10: Support contract-conformant remote clients while validating pilot connectors first

- **Decision**: Define first-release support around conformance to the published gateway contract and
  canonical-auth requirements, while limiting formal compatibility validation to approved pilot
  connectors first.
- **Rationale**: This keeps the external contract vendor-neutral without overcommitting to exhaustive
  compatibility claims before the pilot surface is proven.
- **Alternatives considered**:
  - **Pilot connectors only**: rejected because it would turn the public contract into a connector
    allowlist instead of a standards-based gateway surface.
  - **Universal compatibility claims from day one**: rejected because the feature needs an explicit
    validation boundary for the first production release.

## Decision 11: Continue canonical sessions through upstream IdP outages

- **Decision**: If a customer-managed identity provider becomes unavailable after the platform has
  already issued a valid canonical token, continue honoring the existing canonical session until the
  token expires or becomes invalid; only new sign-ins or token issuance are affected.
- **Rationale**: The gateway trust boundary is the canonical token, not the live upstream IdP
  session. This improves availability without weakening tenant isolation.
- **Alternatives considered**:
  - **Immediately deny existing sessions**: rejected because it would couple gateway availability to
    an upstream identity dependency that is intentionally abstracted behind canonical token issuance.
  - **Short grace-window continuation**: rejected because token lifetime already provides the bounded
    continuation model.
