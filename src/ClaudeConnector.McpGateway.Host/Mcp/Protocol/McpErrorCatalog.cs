using ClaudeConnector.McpGateway.Domain.Errors;

namespace ClaudeConnector.McpGateway.Host.Mcp.Protocol;

public static class McpErrorCatalog
{
    public static string ToConnectorCode(GatewayErrorCode errorCode) =>
        errorCode switch
        {
            GatewayErrorCode.AuthenticationFailed => "authentication_failed",
            GatewayErrorCode.TenantContextInvalid => "tenant_context_invalid",
            GatewayErrorCode.AuthorizationDenied => "authorization_denied",
            GatewayErrorCode.CapabilityUnavailable => "capability_unavailable",
            GatewayErrorCode.ServiceUnavailable => "service_unavailable",
            _ => "validation_failed"
        };

    public static string ToConnectorMessage(GatewayErrorCode errorCode, string? message) =>
        !string.IsNullOrWhiteSpace(message)
            ? message
            : errorCode switch
            {
                GatewayErrorCode.AuthenticationFailed => "Authentication failed. Reauthenticate and retry.",
                GatewayErrorCode.TenantContextInvalid => "Tenant context is invalid for this request. Reauthenticate or contact an administrator.",
                GatewayErrorCode.AuthorizationDenied => "Authorization denied for the current tenant context. Contact an administrator if access should be available.",
                GatewayErrorCode.CapabilityUnavailable => "Capability is currently unavailable.",
                GatewayErrorCode.ServiceUnavailable => "Service is temporarily unavailable. Retry later.",
                _ => "Request validation failed."
            };
}
