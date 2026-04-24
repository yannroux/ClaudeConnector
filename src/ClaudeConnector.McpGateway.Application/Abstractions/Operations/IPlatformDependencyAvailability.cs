namespace ClaudeConnector.McpGateway.Application.Abstractions.Operations;

public interface IPlatformDependencyAvailability
{
    bool IsAvailable { get; }
}
