namespace ClaudeConnector.McpGateway.Domain.Identity;

public enum TenantIdentityMode
{
    SaaSManaged,
    Federated
}

public sealed record TenantIdentityConfiguration(
    string CompanyId,
    TenantIdentityMode Mode,
    string? FederationProvider,
    TrustStatus TrustStatus,
    string CanonicalIssuer,
    DateTimeOffset? LastValidatedUtc)
{
    public bool TrustIsReady => TrustStatus is TrustStatus.Ready;

    public bool MatchesAuthSource(string authSource) =>
        Enum.TryParse<TenantIdentityMode>(authSource, true, out TenantIdentityMode sourceMode)
        && sourceMode == Mode;
}
