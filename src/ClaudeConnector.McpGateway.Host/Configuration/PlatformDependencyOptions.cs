namespace ClaudeConnector.McpGateway.Host.Configuration;

public sealed class PlatformDependencyOptions
{
    public const string SectionName = "PlatformDependencies";

    public string? TenantConfigBaseUrl { get; set; }

    public string? EntitlementsBaseUrl { get; set; }

    public string AuditSink { get; set; } = "otlp";

    public List<TenantDefinition> Tenants { get; set; } = [];
}

public sealed class TenantDefinition
{
    public string CompanyId { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string Status { get; set; } = "Active";

    public string AuthMode { get; set; } = "SaaSManaged";

    public string? FederationProvider { get; set; }

    public string TrustStatus { get; set; } = "Ready";

    public string? CanonicalIssuer { get; set; }

    public string? LastValidatedUtc { get; set; }

    public List<string> AllowedOrigins { get; set; } = [];

    public List<CapabilityDefinition> Capabilities { get; set; } = [];
}

public sealed class CapabilityDefinition
{
    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public List<string> RequiredScopes { get; set; } = [];

    public bool Enabled { get; set; } = true;

    public int? ConcurrencyLimit { get; set; }
}
