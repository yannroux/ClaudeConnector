using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using ClaudeConnector.McpGateway.ContractTests.Support;

namespace ClaudeConnector.McpGateway.ContractTests.Mcp;

public sealed class FlexibleIdentityFederationContractTests : IClassFixture<ContractTestHost>
{
    private readonly ContractTestHost host;
    private readonly HttpClient client;

    public FlexibleIdentityFederationContractTests(ContractTestHost host)
    {
        this.host = host;
        host.Reset();
        client = host.CreateClient();
    }

    [Fact]
    public async Task PostMcp_ShouldExposeIdenticalCapabilitiesAcrossSupportedAuthModes()
    {
        List<string> saasTools = await ListToolsAsync(ContractTestHost.CreateToken("company-123", "user-123"));
        List<string> federatedTools = await ListToolsAsync(ContractTestHost.CreateToken("company-federated", "user-123", "Federated"));

        saasTools.Should().BeEquivalentTo(federatedTools);
    }

    [Fact]
    public async Task PostMcp_ShouldHonorEstablishedFederatedCanonicalToken_WhenUpstreamIdentityProviderFails()
    {
        host.TryCreateToken("company-federated", "user-123", "Federated", out string? establishedToken).Should().BeTrue();
        establishedToken.Should().NotBeNullOrWhiteSpace();

        host.SetFederatedIdentityProviderAvailability(false);
        host.TryCreateToken("company-federated", "user-456", "Federated", out _).Should().BeFalse();

        client.DefaultRequestHeaders.Authorization = new("Bearer", establishedToken);
        HttpResponseMessage response = await client.SendAsync(CreateMcpRequest(new { jsonrpc = "2.0", id = 1, method = "tools/list", @params = new { clientId = "federated-client" } }));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        string payload = await response.Content.ReadAsStringAsync();
        using JsonDocument document = ParseMcpResponse(payload);
        document.RootElement.GetProperty("result").GetProperty("tools").GetArrayLength().Should().BeGreaterThan(0);
    }

    private async Task<List<string>> ListToolsAsync(string token)
    {
        client.DefaultRequestHeaders.Authorization = new("Bearer", token);
        HttpResponseMessage response = await client.SendAsync(CreateMcpRequest(new { jsonrpc = "2.0", id = 1, method = "tools/list", @params = new { clientId = "contract-client" } }));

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
        request.Headers.Add("X-Client-Id", "contract-client");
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
