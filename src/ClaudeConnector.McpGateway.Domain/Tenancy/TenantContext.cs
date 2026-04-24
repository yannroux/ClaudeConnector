using ClaudeConnector.McpGateway.Domain.Security;

namespace ClaudeConnector.McpGateway.Domain.Tenancy;

public enum TenantStatus
{
    Active,
    Suspended,
    Deleted,
    PendingOnboarding
}

public sealed record TenantContext(
    string CompanyId,
    string UserId,
    IReadOnlyCollection<string> Roles,
    IReadOnlyCollection<string> Scopes,
    string AuthSource,
    string CorrelationId)
{
    public static TenantContext Create(CanonicalAccessToken token, string correlationId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(correlationId);

        return new TenantContext(
            token.CompanyId,
            token.UserId,
            token.Roles,
            token.Scopes,
            token.AuthSource,
            correlationId);
    }

    public bool HasRequiredScopes(IEnumerable<string> requiredScopes)
    {
        HashSet<string> grantedScopes = new(Scopes, StringComparer.OrdinalIgnoreCase);
        return requiredScopes.All(grantedScopes.Contains);
    }
}
