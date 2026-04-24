namespace ClaudeConnector.McpGateway.Host.Observability;

public static class TelemetryTags
{
    public const string CompanyId = "gateway.company_id";
    public const string UserId = "gateway.user_id";
    public const string SessionId = "gateway.session_id";
    public const string CorrelationId = "gateway.correlation_id";
    public const string RequestPath = "gateway.request_path";
    public const string AuthSource = "gateway.auth_source";
    public const string AuthMode = "gateway.auth_mode";
    public const string TrustStatus = "gateway.trust_status";
    public const string FailureCategory = "gateway.failure_category";
}
