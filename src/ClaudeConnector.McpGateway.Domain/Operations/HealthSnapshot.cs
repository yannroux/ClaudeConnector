namespace ClaudeConnector.McpGateway.Domain.Operations;

public sealed record HealthSnapshot(
    bool StartupComplete,
    bool Live,
    bool Ready,
    IReadOnlyDictionary<string, string> Dependencies);
