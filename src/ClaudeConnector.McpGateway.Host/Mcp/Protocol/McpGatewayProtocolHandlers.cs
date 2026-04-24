using ClaudeConnector.McpGateway.Application.Capabilities.DiscoverCapabilities;
using ClaudeConnector.McpGateway.Application.Common.Results;
using ClaudeConnector.McpGateway.Application.Sessions.EstablishSession;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace ClaudeConnector.McpGateway.Host.Mcp.Protocol;

public static class McpGatewayProtocolHandlers
{
    public static async ValueTask<ListToolsResult> FilterListToolsAsync(
        RequestContext<ListToolsRequestParams> request,
        ListToolsResult result,
        CancellationToken cancellationToken)
    {
        EstablishSessionResult session = McpGatewayToolSupport.GetSession(request.Services);
        DiscoverCapabilitiesHandler discoverCapabilitiesHandler = request.Services!.GetRequiredService<DiscoverCapabilitiesHandler>();

        OperationResult<CapabilityDiscoveryResult> discovery = await discoverCapabilitiesHandler.HandleAsync(
            new DiscoverCapabilitiesQuery(session.Session),
            cancellationToken);

        if (!discovery.Succeeded || discovery.Value is null)
        {
            throw McpGatewayToolSupport.ToProtocolException(discovery);
        }

        HashSet<string> allowedNames = discovery.Value.Capabilities
            .Select(capability => capability.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // An empty tool list is still a successful discovery outcome. The gateway keeps the response
        // shape stable and lets client/operator guidance explain why no capabilities are available.
        List<Tool> filteredTools = result.Tools
            .Where(tool => allowedNames.Contains(tool.Name))
            .GroupBy(tool => tool.Name, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToList();

        return new ListToolsResult
        {
            Tools = filteredTools
        };
    }
}
