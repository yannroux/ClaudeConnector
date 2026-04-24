using ClaudeConnector.McpGateway.Domain.Security;

namespace ClaudeConnector.McpGateway.Domain.Identity;

public sealed record UserIdentity(
    string UserId,
    string CompanyId,
    string Subject,
    IReadOnlyCollection<string> Roles,
    IReadOnlyCollection<string> Scopes,
    string AuthSource,
    string TokenId)
{
    public static UserIdentity FromToken(CanonicalAccessToken token) =>
        new(
            token.UserId,
            token.CompanyId,
            token.Subject,
            token.Roles,
            token.Scopes,
            token.AuthSource,
            token.Jti);
}
