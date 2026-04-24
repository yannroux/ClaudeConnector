using ClaudeConnector.McpGateway.Application.Identity.EvaluateTenantIdentityConfiguration;
using ClaudeConnector.McpGateway.Application.Abstractions.Platform;
using ClaudeConnector.McpGateway.Domain.Sessions;

namespace ClaudeConnector.McpGateway.Application.Sessions.EstablishSession;

public sealed record EstablishSessionResult(
    McpSession Session,
    TenantRecord Tenant,
    TenantIdentityEvaluationResult IdentityEvaluation);
