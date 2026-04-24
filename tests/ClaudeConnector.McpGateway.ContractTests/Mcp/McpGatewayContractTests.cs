using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using ClaudeConnector.McpGateway.ContractTests.Support;

namespace ClaudeConnector.McpGateway.ContractTests.Mcp;

public sealed class McpGatewayContractTests : IClassFixture<ContractTestHost>
{
    private readonly HttpClient client;

    public McpGatewayContractTests(ContractTestHost host)
    {
        host.Reset();
        client = host.CreateClient();
    }

    [Fact]
    public async Task PostMcp_ShouldRequireCanonicalAuthentication()
    {
        HttpResponseMessage response = await client.SendAsync(CreateInitializeRequest("test-client"));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        string payload = await response.Content.ReadAsStringAsync();
        payload.Should().Contain("authentication_failed");
    }

    [Fact]
    public async Task PostMcp_ShouldOnlyExposeEntitledCapabilities()
    {
        client.DefaultRequestHeaders.Authorization = new("Bearer", ContractTestHost.CreateToken("company-123", "user-123"));

        HttpResponseMessage response = await client.SendAsync(CreateMcpRequest(new { jsonrpc = "2.0", id = 1, method = "tools/list", @params = new { clientId = "test-client" } }));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        string payload = await response.Content.ReadAsStringAsync();

        using JsonDocument document = ParseMcpResponse(payload);
        List<string> toolNames = document.RootElement
            .GetProperty("result")
            .GetProperty("tools")
            .EnumerateArray()
            .Select(tool => tool.GetProperty("name").GetString()!)
            .ToList();

        toolNames.Should().BeEquivalentTo(["tenant.echo", "tenant.health"]);
        toolNames.Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public async Task PostMcp_ShouldInvokeAuthorizedCapability()
    {
        client.DefaultRequestHeaders.Authorization = new("Bearer", ContractTestHost.CreateToken("company-123", "user-123"));

        HttpResponseMessage response = await client.SendAsync(CreateMcpRequest(new
        {
            jsonrpc = "2.0",
            id = 1,
            method = "tools/call",
            @params = new
            {
                clientId = "test-client",
                name = "tenant.echo",
                arguments = new { message = "hello" }
            }
        }));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        string payload = await response.Content.ReadAsStringAsync();
        payload.Should().Contain("hello");
        payload.Should().Contain("company-123");
    }

    [Fact]
    public async Task PostMcp_ShouldReturnStableTenantContextError_WhenClaimsAreAmbiguous()
    {
        client.DefaultRequestHeaders.Authorization = new("Bearer", ContractTestHost.CreateToken(string.Empty, "user-123"));

        HttpResponseMessage response = await client.SendAsync(CreateInitializeRequest("test-client"));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        string payload = await response.Content.ReadAsStringAsync();
        payload.Should().Contain("tenant_context_invalid");
    }

    [Fact]
    public async Task PostMcp_ShouldDenyDeletedTenant()
    {
        client.DefaultRequestHeaders.Authorization = new("Bearer", ContractTestHost.CreateToken("company-deleted", "user-123"));

        HttpResponseMessage response = await client.SendAsync(CreateMcpRequest(new { jsonrpc = "2.0", id = 1, method = "tools/list", @params = new { clientId = "test-client" } }));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        string payload = await response.Content.ReadAsStringAsync();
        payload.Should().Contain("authorization_denied");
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
