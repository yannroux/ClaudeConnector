using ClaudeConnector.McpGateway.Domain.Identity;

namespace ClaudeConnector.McpGateway.Application.Identity.EvaluateTenantIdentityConfiguration;

public sealed record TenantIdentityEvaluationResult(
    TenantIdentityConfiguration Configuration,
    string AuthSource);
