using FluentAssertions;
using ClaudeConnector.McpGateway.Application.Abstractions.Operations;
using ClaudeConnector.McpGateway.Application.Operations;

namespace ClaudeConnector.McpGateway.Application.UnitTests.Operations;

public sealed class HealthSnapshotServiceTests
{
    [Fact]
    public async Task GetSnapshotAsync_ShouldReportReadyWhenStartupCompleteAndDependenciesHealthy()
    {
        HealthSnapshotService service = new(
            new DependencyReadinessEvaluator(
            [
                new StubProbe("token_metadata", true, "healthy"),
                new StubProbe("platform_dependencies", true, "healthy")
            ]),
            new StubRuntimeStateProvider(startupComplete: true, isDraining: false));

        Domain.Operations.HealthSnapshot snapshot = await service.GetSnapshotAsync(CancellationToken.None);

        snapshot.StartupComplete.Should().BeTrue();
        snapshot.Ready.Should().BeTrue();
        snapshot.Dependencies["shutdown"].Should().Be("accepting_traffic");
    }

    [Fact]
    public async Task GetSnapshotAsync_ShouldFailReadinessDuringGracefulShutdown()
    {
        HealthSnapshotService service = new(
            new DependencyReadinessEvaluator(
            [
                new StubProbe("token_metadata", true, "healthy")
            ]),
            new StubRuntimeStateProvider(startupComplete: true, isDraining: true));

        Domain.Operations.HealthSnapshot snapshot = await service.GetSnapshotAsync(CancellationToken.None);

        snapshot.Live.Should().BeTrue();
        snapshot.Ready.Should().BeFalse();
        snapshot.Dependencies["shutdown"].Should().Be("draining");
    }

    private sealed class StubRuntimeStateProvider(bool startupComplete, bool isDraining) : IRuntimeStateProvider
    {
        public bool StartupComplete { get; } = startupComplete;

        public bool IsDraining { get; } = isDraining;
    }

    private sealed class StubProbe(string name, bool isReady, string status) : IDependencyReadinessProbe
    {
        public string Name { get; } = name;

        public Task<DependencyReadiness> EvaluateAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new DependencyReadiness(Name, isReady, status));
    }
}
