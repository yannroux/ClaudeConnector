namespace ClaudeConnector.McpGateway.Application.Abstractions.Operations;

public interface IDependencyReadinessProbe
{
    string Name { get; }

    Task<DependencyReadiness> EvaluateAsync(CancellationToken cancellationToken);
}

public sealed record DependencyReadiness(
    string Name,
    bool IsReady,
    string Status);
