using ClaudeConnector.McpGateway.Application.Abstractions.Operations;

namespace ClaudeConnector.McpGateway.Application.Operations;

public sealed class DependencyReadinessEvaluator(IEnumerable<IDependencyReadinessProbe> probes)
{
    public async Task<DependencyReadinessSummary> EvaluateAsync(CancellationToken cancellationToken)
    {
        Dictionary<string, string> dependencies = new(StringComparer.OrdinalIgnoreCase);
        bool allReady = true;

        foreach (IDependencyReadinessProbe probe in probes)
        {
            DependencyReadiness readiness = await probe.EvaluateAsync(cancellationToken);
            dependencies[readiness.Name] = readiness.Status;
            allReady &= readiness.IsReady;
        }

        return new DependencyReadinessSummary(allReady, dependencies);
    }
}

public sealed record DependencyReadinessSummary(
    bool AllReady,
    IReadOnlyDictionary<string, string> Dependencies);
