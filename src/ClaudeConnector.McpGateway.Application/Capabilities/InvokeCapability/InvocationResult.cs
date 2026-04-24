using ClaudeConnector.McpGateway.Domain.Capabilities;

namespace ClaudeConnector.McpGateway.Application.Capabilities.InvokeCapability;

public sealed record InvocationResult(CapabilityInvocation Invocation, object Payload);
