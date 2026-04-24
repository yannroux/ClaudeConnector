using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using ClaudeConnector.McpGateway.IntegrationTests.Support;

namespace ClaudeConnector.McpGateway.IntegrationTests.Identity;

public sealed class FlexibleIdentityFederationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory factory;
    private readonly HttpClient client;

    public FlexibleIdentityFederationTests(CustomWebApplicationFactory factory)
    {
        this.factory = factory;
        factory.PlatformServices.Reset();
        client = factory.CreateClient();
    }

    [Fact]
    public async Task ShouldProvideSameDiscoveryForSaasManagedAndFederatedCanonicalTokens()
    {
        List<string> saasTools = await ListToolsAsync(FakePlatformServices.CreateToken(
            CustomWebApplicationFactory.Issuer,
            CustomWebApplicationFactory.Audience,
            CustomWebApplicationFactory.SigningKey,
            "company-123",
            "user-123"));

        List<string> federatedTools = await ListToolsAsync(FakePlatformServices.CreateToken(
            CustomWebApplicationFactory.Issuer,
            CustomWebApplicationFactory.Audience,
            CustomWebApplicationFactory.SigningKey,
            "company-federated",
            "user-123",
            "Federated"));

        federatedTools.Should().BeEquivalentTo(saasTools);
    }

    [Fact]
    public async Task ShouldHonorEstablishedFederatedCanonicalToken_WhenUpstreamIdentityProviderFails()
    {
        factory.PlatformServices.TryCreateToken(
            CustomWebApplicationFactory.Issuer,
            CustomWebApplicationFactory.Audience,
            CustomWebApplicationFactory.SigningKey,
            "company-federated",
            "user-123",
            "Federated",
            out string? establishedToken).Should().BeTrue();

        factory.PlatformServices.SetFederatedIdentityProviderAvailability(false);
        factory.PlatformServices.TryCreateToken(
            CustomWebApplicationFactory.Issuer,
            CustomWebApplicationFactory.Audience,
            CustomWebApplicationFactory.SigningKey,
            "company-federated",
            "user-456",
            "Federated",
            out _).Should().BeFalse();

        client.DefaultRequestHeaders.Authorization = new("Bearer", establishedToken);
        HttpResponseMessage response = await client.SendAsync(CreateMcpRequest(new { jsonrpc = "2.0", id = 1, method = "tools/list", @params = new { clientId = "identity-client" } }));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        string payload = await response.Content.ReadAsStringAsync();
        payload.Should().Contain("tenant.echo");
    }

    [Fact]
    public async Task ShouldDenyMisconfiguredFederationTrust()
    {
        client.DefaultRequestHeaders.Authorization = new(
            "Bearer",
            FakePlatformServices.CreateToken(
                CustomWebApplicationFactory.Issuer,
                CustomWebApplicationFactory.Audience,
                CustomWebApplicationFactory.SigningKey,
                "company-misconfigured-federated",
                "user-123",
                "Federated"));

        HttpResponseMessage response = await client.SendAsync(CreateMcpRequest(new { jsonrpc = "2.0", id = 1, method = "tools/list", @params = new { clientId = "identity-client" } }));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        string payload = await response.Content.ReadAsStringAsync();
        payload.Should().Contain("authorization_denied");
    }

    private async Task<List<string>> ListToolsAsync(string token)
    {
        client.DefaultRequestHeaders.Authorization = new("Bearer", token);
        HttpResponseMessage response = await client.SendAsync(CreateMcpRequest(new { jsonrpc = "2.0", id = 1, method = "tools/list", @params = new { clientId = "identity-client" } }));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        string payload = await response.Content.ReadAsStringAsync();
        using JsonDocument document = ParseMcpResponse(payload);
        return document.RootElement
            .GetProperty("result")
            .GetProperty("tools")
            .EnumerateArray()
            .Select(tool => tool.GetProperty("name").GetString()!)
            .ToList();
    }

    private static HttpRequestMessage CreateMcpRequest<T>(T payload)
    {
        HttpRequestMessage request = new(HttpMethod.Post, "/mcp")
        {
            Content = JsonContent.Create(payload)
        };
        request.Headers.Accept.ParseAdd("application/json");
        request.Headers.Accept.ParseAdd("text/event-stream");
        request.Headers.Add("X-Client-Id", "identity-client");
        return request;
    }

    private static JsonDocument ParseMcpResponse(string payload)
    {
        string trimmedPayload = payload.Trim();
        if (trimmedPayload.StartsWith('{'))
        {
            return JsonDocument.Parse(trimmedPayload);
        }

        string jsonPayload = string.Join(
            "\n",
            trimmedPayload
                .Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Where(line => line.StartsWith("data:", StringComparison.Ordinal))
                .Select(line => line["data:".Length..].TrimStart()));

        return JsonDocument.Parse(jsonPayload);
    }
}
