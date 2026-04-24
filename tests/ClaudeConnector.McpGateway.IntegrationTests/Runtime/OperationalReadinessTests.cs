using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using ClaudeConnector.McpGateway.Host.Runtime;
using ClaudeConnector.McpGateway.IntegrationTests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace ClaudeConnector.McpGateway.IntegrationTests.Runtime;

public sealed class OperationalReadinessTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory factory;
    private readonly HttpClient client;

    public OperationalReadinessTests(CustomWebApplicationFactory factory)
    {
        this.factory = factory;
        factory.PlatformServices.Reset();
        client = factory.CreateClient();
    }

    [Fact]
    public async Task ShouldReportReadyWhenConfigurationAndDependenciesAreLoaded()
    {
        HttpResponseMessage response = await client.GetAsync("/health/ready");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using JsonDocument document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("ready").GetBoolean().Should().BeTrue();
        document.RootElement.GetProperty("status").GetString().Should().Be("ready");
    }

    [Fact]
    public async Task ShouldFailClosedWhenPlatformDependenciesAreUnavailable()
    {
        factory.PlatformServices.SetPlatformDependenciesAvailable(false);

        HttpResponseMessage readinessResponse = await client.GetAsync("/health/ready");
        readinessResponse.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);

        client.DefaultRequestHeaders.Authorization = new(
            "Bearer",
            FakePlatformServices.CreateToken(
                CustomWebApplicationFactory.Issuer,
                CustomWebApplicationFactory.Audience,
                CustomWebApplicationFactory.SigningKey,
                "company-123",
                "user-123"));

        HttpResponseMessage mcpResponse = await client.SendAsync(CreateInitializeRequest("runtime-client"));

        mcpResponse.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        string payload = await mcpResponse.Content.ReadAsStringAsync();
        payload.Should().Contain("service_unavailable");
    }

    [Fact]
    public async Task ShouldDrainProtectedTrafficDuringGracefulShutdown()
    {
        using CustomWebApplicationFactory drainingFactory = new();
        drainingFactory.PlatformServices.Reset();
        HttpClient drainingClient = drainingFactory.CreateClient();
        GracefulShutdownService shutdownService = drainingFactory.Services.GetRequiredService<GracefulShutdownService>();
        shutdownService.BeginShutdown();

        HttpResponseMessage readinessResponse = await drainingClient.GetAsync("/health/ready");
        readinessResponse.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);

        drainingClient.DefaultRequestHeaders.Authorization = new(
            "Bearer",
            FakePlatformServices.CreateToken(
                CustomWebApplicationFactory.Issuer,
                CustomWebApplicationFactory.Audience,
                CustomWebApplicationFactory.SigningKey,
                "company-123",
                "user-123"));

        HttpResponseMessage mcpResponse = await drainingClient.SendAsync(CreateInitializeRequest("runtime-client"));

        mcpResponse.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
    }

    private static HttpRequestMessage CreateInitializeRequest(string clientId)
    {
        HttpRequestMessage request = new(HttpMethod.Post, "/mcp")
        {
            Content = JsonContent.Create(new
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
            })
        };
        request.Headers.Accept.ParseAdd("application/json");
        request.Headers.Accept.ParseAdd("text/event-stream");
        request.Headers.Add("X-Client-Id", clientId);
        return request;
    }
}
