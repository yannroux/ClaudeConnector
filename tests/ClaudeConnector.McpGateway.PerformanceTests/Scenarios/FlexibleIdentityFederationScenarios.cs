using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;

namespace ClaudeConnector.McpGateway.PerformanceTests.Scenarios;

public sealed class FlexibleIdentityFederationScenarios : IClassFixture<ScenarioBootstrap>
{
    private readonly HttpClient client;

    public FlexibleIdentityFederationScenarios(ScenarioBootstrap bootstrap)
    {
        client = bootstrap.CreateClient();
    }

    [Theory]
    [InlineData("company-123", "SaaSManaged")]
    [InlineData("company-federated", "Federated")]
    public async Task Initialize_ShouldStayWithinBudgetAcrossIdentityModes(string companyId, string authSource)
    {
        client.DefaultRequestHeaders.Authorization = new("Bearer", ScenarioBootstrap.CreateToken(companyId, "user-123", authSource));

        Stopwatch stopwatch = Stopwatch.StartNew();
        HttpResponseMessage response = await client.SendAsync(CreateInitializeRequest("perf-client"));
        stopwatch.Stop();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(2));
    }

    [Theory]
    [InlineData("company-123", "SaaSManaged")]
    [InlineData("company-federated", "Federated")]
    public async Task Discovery_ShouldStayWithinBudgetAcrossIdentityModes(string companyId, string authSource)
    {
        client.DefaultRequestHeaders.Authorization = new("Bearer", ScenarioBootstrap.CreateToken(companyId, "user-123", authSource));

        Stopwatch stopwatch = Stopwatch.StartNew();
        HttpResponseMessage response = await client.SendAsync(CreateMcpRequest(new { jsonrpc = "2.0", id = 1, method = "tools/list", @params = new { clientId = "perf-client" } }));
        stopwatch.Stop();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(1));
    }

    [Theory]
    [InlineData("company-123", "SaaSManaged")]
    [InlineData("company-federated", "Federated")]
    public async Task Invocation_ShouldStayWithinBudgetAcrossIdentityModes(string companyId, string authSource)
    {
        client.DefaultRequestHeaders.Authorization = new("Bearer", ScenarioBootstrap.CreateToken(companyId, "user-123", authSource));

        Stopwatch stopwatch = Stopwatch.StartNew();
        HttpResponseMessage response = await client.SendAsync(CreateMcpRequest(new
        {
            jsonrpc = "2.0",
            id = 1,
            method = "tools/call",
            @params = new
            {
                clientId = "perf-client",
                name = "tenant.echo",
                arguments = new { message = "perf" }
            }
        }));
        stopwatch.Stop();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(3));
    }

    private static HttpRequestMessage CreateInitializeRequest(string clientId) =>
        CreateMcpRequest(
            new
            {
                jsonrpc = "2.0",
                id = 1,
                method = "initialize",
                @params = new
                {
                    protocolVersion = "2025-03-26",
                    capabilities = new { },
                    clientInfo = new
                    {
                        name = clientId,
                        version = "1.0.0"
                    }
                }
            });

    private static HttpRequestMessage CreateMcpRequest<T>(T payload)
    {
        HttpRequestMessage request = new(HttpMethod.Post, "/mcp")
        {
            Content = JsonContent.Create(payload)
        };
        request.Headers.Accept.ParseAdd("application/json");
        request.Headers.Accept.ParseAdd("text/event-stream");
        request.Headers.Add("X-Client-Id", "perf-client");
        return request;
    }
}
