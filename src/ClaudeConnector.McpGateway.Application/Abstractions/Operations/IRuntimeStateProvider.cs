namespace ClaudeConnector.McpGateway.Application.Abstractions.Operations;

public interface IRuntimeStateProvider
{
    bool StartupComplete { get; }

    bool IsDraining { get; }
}
