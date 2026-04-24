using ClaudeConnector.McpGateway.Application.Abstractions.Auditing;
using Microsoft.Extensions.Logging;

namespace ClaudeConnector.McpGateway.Infrastructure.Auditing;

public sealed class OpenTelemetryAuditSink(
    ILogger<OpenTelemetryAuditSink> logger,
    AuditEventFactory auditEventFactory) : IAuditSink
{
    public Task WriteAsync(AuditRecord auditRecord, CancellationToken cancellationToken)
    {
        AuditLogState auditState = auditEventFactory.Create(auditRecord);
        logger.LogInformation(
            "Audit event {EventType} outcome {Outcome} company {CompanyId} user {UserId} session {SessionId} correlation {CorrelationId} detail {DetailCode} authSource {AuthSource} authMode {AuthMode} trustStatus {TrustStatus} failureCategory {FailureCategory}",
            auditState.EventType,
            auditState.Outcome,
            auditState.CompanyId,
            auditState.UserId,
            auditState.SessionId,
            auditState.CorrelationId,
            auditState.DetailCode,
            auditState.AuthSource,
            auditState.AuthMode,
            auditState.TrustStatus,
            auditState.FailureCategory);

        return Task.CompletedTask;
    }
}
