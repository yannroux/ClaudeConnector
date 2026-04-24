using ClaudeConnector.McpGateway.Application.Abstractions.Operations;
using ClaudeConnector.McpGateway.Domain.Operations;

namespace ClaudeConnector.McpGateway.Application.Operations;

public sealed class HealthSnapshotService(
    DependencyReadinessEvaluator dependencyReadinessEvaluator,
    IRuntimeStateProvider runtimeStateProvider)
{
    public async Task<HealthSnapshot> GetSnapshotAsync(CancellationToken cancellationToken)
    {
        DependencyReadinessSummary readiness = await dependencyReadinessEvaluator.EvaluateAsync(cancellationToken);
        Dictionary<string, string> dependencies = new(readiness.Dependencies, StringComparer.OrdinalIgnoreCase)
        {
            ["shutdown"] = runtimeStateProvider.IsDraining ? "draining" : "accepting_traffic"
        };

        bool ready = runtimeStateProvider.StartupComplete
            && !runtimeStateProvider.IsDraining
            && readiness.AllReady;

        return new HealthSnapshot(
            runtimeStateProvider.StartupComplete,
            true,
            ready,
            dependencies);
    }
}
