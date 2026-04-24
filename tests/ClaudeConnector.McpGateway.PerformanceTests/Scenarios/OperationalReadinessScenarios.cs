using System.Diagnostics;
using System.Net;
using FluentAssertions;

namespace ClaudeConnector.McpGateway.PerformanceTests.Scenarios;

public sealed class OperationalReadinessScenarios : IClassFixture<ScenarioBootstrap>
{
    private readonly ScenarioBootstrap bootstrap;
    private readonly HttpClient client;

    public OperationalReadinessScenarios(ScenarioBootstrap bootstrap)
    {
        this.bootstrap = bootstrap;
        bootstrap.SetPlatformDependenciesAvailable(true);
        client = bootstrap.CreateClient();
    }

    [Fact]
    public async Task StartupAndReadyProbes_ShouldBecomeHealthyWithinBudget()
    {
        Stopwatch stopwatch = Stopwatch.StartNew();
        HttpResponseMessage startup = await client.GetAsync("/health/startup");
        HttpResponseMessage ready = await client.GetAsync("/health/ready");
        stopwatch.Stop();

        startup.StatusCode.Should().Be(HttpStatusCode.OK);
        ready.StatusCode.Should().Be(HttpStatusCode.OK);
        stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(60));
    }

    [Fact]
    public async Task Readiness_ShouldFailFastWhenDependenciesDegrade()
    {
        bootstrap.SetPlatformDependenciesAvailable(false);

        Stopwatch stopwatch = Stopwatch.StartNew();
        HttpResponseMessage response = await client.GetAsync("/health/ready");
        stopwatch.Stop();

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task Liveness_ShouldRemainAvailableAcrossRepeatedChecks()
    {
        bootstrap.SetPlatformDependenciesAvailable(true);

        Stopwatch stopwatch = Stopwatch.StartNew();
        for (int index = 0; index < 5; index++)
        {
            HttpResponseMessage response = await client.GetAsync("/health/live");
            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        stopwatch.Stop();
        stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(5));
    }
}
