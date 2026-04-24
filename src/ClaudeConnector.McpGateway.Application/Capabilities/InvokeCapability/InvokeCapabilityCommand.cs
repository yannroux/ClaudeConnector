using System.Text.Json;
using ClaudeConnector.McpGateway.Domain.Sessions;

namespace ClaudeConnector.McpGateway.Application.Capabilities.InvokeCapability;

public sealed record InvokeCapabilityCommand(McpSession Session, string CapabilityName, JsonElement Arguments);
