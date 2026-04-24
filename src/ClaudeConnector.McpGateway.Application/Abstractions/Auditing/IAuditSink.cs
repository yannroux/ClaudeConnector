namespace ClaudeConnector.McpGateway.Application.Abstractions.Auditing;

public interface IAuditSink
{
    Task WriteAsync(AuditRecord auditRecord, CancellationToken cancellationToken);
}

public sealed record AuditRecord(
    string EventType,
    string Outcome,
    string CorrelationId,
    string? CompanyId = null,
    string? UserId = null,
    string? SessionId = null,
    string? DetailCode = null,
    string? AuthSource = null,
    string? AuthMode = null,
    string? TrustStatus = null,
    string? FailureCategory = null);
