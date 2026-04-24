using ClaudeConnector.McpGateway.Application.Abstractions.Auditing;

namespace ClaudeConnector.McpGateway.Infrastructure.Auditing;

public sealed class AuditEventFactory
{
    public AuditLogState Create(AuditRecord auditRecord) =>
        new(
            auditRecord.EventType,
            auditRecord.Outcome,
            auditRecord.CorrelationId,
            auditRecord.CompanyId,
            auditRecord.UserId,
            auditRecord.SessionId,
            auditRecord.DetailCode,
            auditRecord.AuthSource,
            auditRecord.AuthMode,
            auditRecord.TrustStatus,
            auditRecord.FailureCategory);
}

public sealed record AuditLogState(
    string EventType,
    string Outcome,
    string CorrelationId,
    string? CompanyId,
    string? UserId,
    string? SessionId,
    string? DetailCode,
    string? AuthSource,
    string? AuthMode,
    string? TrustStatus,
    string? FailureCategory);
