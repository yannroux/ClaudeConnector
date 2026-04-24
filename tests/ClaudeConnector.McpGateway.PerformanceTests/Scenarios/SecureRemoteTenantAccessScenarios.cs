using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;

namespace ClaudeConnector.McpGateway.PerformanceTests.Scenarios;

public sealed class SecureRemoteTenantAccessScenarios : IClassFixture<ScenarioBootstrap>
{
    private readonly HttpClient client;

    public SecureRemoteTenantAccessScenarios(ScenarioBootstrap bootstrap)
    {
        client = bootstrap.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", ScenarioBootstrap.CreateToken());
    }

    [Fact]
    public async Task Initialize_ShouldCompleteWithinConnectionBudget()
    {
        Stopwatch stopwatch = Stopwatch.StartNew();
        HttpResponseMessage response = await client.SendAsync(CreateInitializeRequest("perf-client"));
        stopwatch.Stop();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(2));
    }

    [Fact]
    public async Task Discovery_ShouldCompleteWithinBudget()
    {
        Stopwatch stopwatch = Stopwatch.StartNew();
        HttpResponseMessage response = await client.SendAsync(CreateMcpRequest(new { jsonrpc = "2.0", id = 1, method = "tools/list", @params = new { clientId = "perf-client" } }, "perf-client"));
        stopwatch.Stop();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task Invocation_ShouldReturnWithinBudget()
    {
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
        }, "perf-client"));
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
            },
            clientId);

    private static HttpRequestMessage CreateMcpRequest<T>(T payload, string? clientId = null)
    {
        HttpRequestMessage request = new(HttpMethod.Post, "/mcp")
        {
            Content = JsonContent.Create(payload)
        };
        request.Headers.Accept.ParseAdd("application/json");
        request.Headers.Accept.ParseAdd("text/event-stream");
        if (!string.IsNullOrWhiteSpace(clientId))
        {
            request.Headers.Add("X-Client-Id", clientId);
        }

        return request;
    }
}
