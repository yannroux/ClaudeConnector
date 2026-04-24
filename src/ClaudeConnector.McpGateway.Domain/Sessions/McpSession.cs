using ClaudeConnector.McpGateway.Domain.Identity;
using ClaudeConnector.McpGateway.Domain.Tenancy;

namespace ClaudeConnector.McpGateway.Domain.Sessions;

public enum SessionState
{
    Opening,
    Active,
    Degraded,
    Closing,
    Closed,
    Denied
}

public sealed record McpSession(
    string SessionId,
    TenantContext TenantContext,
    UserIdentity UserIdentity,
    string? ClientId,
    string Transport,
    SessionState State,
    DateTimeOffset OpenedAtUtc,
    DateTimeOffset LastActivityUtc,
    string CorrelationId)
{
    public static McpSession OpenActive(
        TenantContext tenantContext,
        UserIdentity userIdentity,
        string? clientId,
        string correlationId,
        TimeProvider timeProvider) =>
        new(
            Guid.NewGuid().ToString("N"),
            tenantContext,
            userIdentity,
            clientId,
            "streamable-http",
            SessionState.Active,
            timeProvider.GetUtcNow(),
            timeProvider.GetUtcNow(),
            correlationId);
}
