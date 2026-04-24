using ClaudeConnector.McpGateway.Domain.Capabilities;

namespace ClaudeConnector.McpGateway.Application.Capabilities.DiscoverCapabilities;

public sealed record CapabilityDiscoveryResult(IReadOnlyCollection<CapabilityDescriptor> Capabilities);
