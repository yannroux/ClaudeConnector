namespace ClaudeConnector.McpGateway.Domain.Capabilities;

public enum InvocationStatus
{
    Accepted,
    Running,
    Succeeded,
    Failed,
    Denied,
    TimedOut,
    Cancelled
}

public sealed record CapabilityInvocation(
    string InvocationId,
    string SessionId,
    string CompanyId,
    string UserId,
    string CapabilityName,
    InvocationStatus Status,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset? CompletedAtUtc)
{
    public static CapabilityInvocation Begin(
        string sessionId,
        string companyId,
        string userId,
        string capabilityName,
        TimeProvider timeProvider) =>
        new(
            Guid.NewGuid().ToString("N"),
            sessionId,
            companyId,
            userId,
            capabilityName,
            InvocationStatus.Running,
            timeProvider.GetUtcNow(),
            null);

    public CapabilityInvocation Complete(TimeProvider timeProvider) =>
        this with { Status = InvocationStatus.Succeeded, CompletedAtUtc = timeProvider.GetUtcNow() };
}
