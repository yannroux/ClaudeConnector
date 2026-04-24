namespace ClaudeConnector.McpGateway.Domain.Errors;

public enum GatewayErrorCode
{
    AuthenticationFailed,
    TenantContextInvalid,
    AuthorizationDenied,
    CapabilityUnavailable,
    ServiceUnavailable,
    ValidationFailed
}
