using System.Net;
using System.Text.Json;
using FluentAssertions;
using ClaudeConnector.McpGateway.ContractTests.Support;

namespace ClaudeConnector.McpGateway.ContractTests.Runtime;

public sealed class HealthRuntimeContractTests : IClassFixture<ContractTestHost>
{
    private readonly HttpClient client;

    public HealthRuntimeContractTests(ContractTestHost host)
    {
        host.Reset();
        client = host.CreateClient();
    }

    [Fact]
    public async Task GetLive_ShouldReturnLivenessPayload()
    {
        HttpResponseMessage response = await client.GetAsync("/health/live");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        string payload = await response.Content.ReadAsStringAsync();
        payload.Should().Contain("live");
    }

    [Fact]
    public async Task GetReady_ShouldReturnReadinessStatus()
    {
        HttpResponseMessage response = await client.GetAsync("/health/ready");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using JsonDocument document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("status").GetString().Should().Be("ready");
        document.RootElement.GetProperty("ready").GetBoolean().Should().BeTrue();
    }

    [Fact]
    public async Task GetStartup_ShouldReturnStartupCompletionPayload()
    {
        HttpResponseMessage response = await client.GetAsync("/health/startup");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using JsonDocument document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("startupComplete").GetBoolean().Should().BeTrue();
    }
}
