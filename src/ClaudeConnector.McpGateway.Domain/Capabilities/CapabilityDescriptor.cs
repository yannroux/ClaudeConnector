namespace ClaudeConnector.McpGateway.Domain.Capabilities;

public sealed record CapabilityDescriptor(
    string Name,
    string Description,
    IReadOnlyCollection<string> RequiredScopes,
    bool Enabled = true,
    int? ConcurrencyLimit = null);
