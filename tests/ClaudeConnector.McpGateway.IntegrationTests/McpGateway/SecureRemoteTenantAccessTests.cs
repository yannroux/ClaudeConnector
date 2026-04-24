using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using ClaudeConnector.McpGateway.IntegrationTests.Support;

namespace ClaudeConnector.McpGateway.IntegrationTests.McpGateway;

public sealed class SecureRemoteTenantAccessTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory factory;
    private readonly HttpClient client;

    public SecureRemoteTenantAccessTests(CustomWebApplicationFactory factory)
    {
        this.factory = factory;
        factory.PlatformServices.Reset();
        client = factory.CreateClient();
    }

    [Fact]
    public async Task ShouldAllowValidCanonicalToken()
    {
        client.DefaultRequestHeaders.Authorization = new(
            "Bearer",
            FakePlatformServices.CreateToken(CustomWebApplicationFactory.Issuer, CustomWebApplicationFactory.Audience, CustomWebApplicationFactory.SigningKey, "company-123", "user-123"));

        HttpResponseMessage response = await client.SendAsync(CreateInitializeRequest("test-client"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        string payload = await response.Content.ReadAsStringAsync();
        payload.Should().Contain("claud4data-mcp-gateway");
    }

    [Fact]
    public async Task ShouldRejectInvalidToken()
    {
        client.DefaultRequestHeaders.Authorization = new("Bearer", "not-a-jwt");

        HttpResponseMessage response = await client.SendAsync(CreateInitializeRequest("test-client"));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ShouldDenySuspendedTenant()
    {
        client.DefaultRequestHeaders.Authorization = new(
            "Bearer",
            FakePlatformServices.CreateToken(CustomWebApplicationFactory.Issuer, CustomWebApplicationFactory.Audience, CustomWebApplicationFactory.SigningKey, "company-suspended", "user-123"));

        HttpResponseMessage response = await client.SendAsync(CreateMcpRequest(new { jsonrpc = "2.0", id = 1, method = "tools/list", @params = new { clientId = "test-client" } }, "test-client"));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        string payload = await response.Content.ReadAsStringAsync();
        payload.Should().Contain("authorization_denied");
    }

    [Fact]
    public async Task ShouldDenyDeletedTenant()
    {
        client.DefaultRequestHeaders.Authorization = new(
            "Bearer",
            FakePlatformServices.CreateToken(CustomWebApplicationFactory.Issuer, CustomWebApplicationFactory.Audience, CustomWebApplicationFactory.SigningKey, "company-deleted", "user-123"));

        HttpResponseMessage response = await client.SendAsync(CreateMcpRequest(new { jsonrpc = "2.0", id = 1, method = "tools/list", @params = new { clientId = "test-client" } }, "test-client"));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        string payload = await response.Content.ReadAsStringAsync();
        payload.Should().Contain("authorization_denied");
    }

    [Fact]
    public async Task ShouldKeepInvocationTenantSafe()
    {
        client.DefaultRequestHeaders.Authorization = new(
            "Bearer",
            FakePlatformServices.CreateToken(CustomWebApplicationFactory.Issuer, CustomWebApplicationFactory.Audience, CustomWebApplicationFactory.SigningKey, "company-123", "user-123"));

        HttpResponseMessage response = await client.SendAsync(CreateMcpRequest(new
        {
            jsonrpc = "2.0",
            id = 1,
            method = "tools/call",
            @params = new
            {
                clientId = "test-client",
                name = "tenant.echo",
                arguments = new { message = "tenant-safe" }
            }
        }, "test-client"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        string payload = await response.Content.ReadAsStringAsync();
        payload.Should().Contain("company-123");
        payload.Should().NotContain("company-suspended");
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
