using ClaudeConnector.McpGateway.Application.Abstractions.Platform;
using ClaudeConnector.McpGateway.Application.Common.Results;

namespace ClaudeConnector.McpGateway.Application.Capabilities.DiscoverCapabilities;

public sealed class DiscoverCapabilitiesHandler(IEntitlementReader entitlementReader)
{
    public async Task<OperationResult<CapabilityDiscoveryResult>> HandleAsync(
        DiscoverCapabilitiesQuery query,
        CancellationToken cancellationToken)
    {
        IReadOnlyCollection<Domain.Capabilities.CapabilityDescriptor> capabilities =
            await entitlementReader.GetCapabilitiesAsync(query.Session.TenantContext.CompanyId, cancellationToken);

        Domain.Capabilities.CapabilityDescriptor[] filtered = capabilities
            .Where(static capability => capability.Enabled)
            .Where(capability => query.Session.TenantContext.HasRequiredScopes(capability.RequiredScopes))
            .OrderBy(static capability => capability.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return OperationResult<CapabilityDiscoveryResult>.Success(new CapabilityDiscoveryResult(filtered));
    }
}
