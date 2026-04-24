using ClaudeConnector.McpGateway.Domain.Sessions;

namespace ClaudeConnector.McpGateway.Application.Capabilities.DiscoverCapabilities;

public sealed record DiscoverCapabilitiesQuery(McpSession Session);
