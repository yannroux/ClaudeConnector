using ClaudeConnector.McpGateway.Domain.Capabilities;

namespace ClaudeConnector.McpGateway.Application.Abstractions.Platform;

public interface IEntitlementReader
{
    Task<IReadOnlyCollection<CapabilityDescriptor>> GetCapabilitiesAsync(string companyId, CancellationToken cancellationToken);
}
