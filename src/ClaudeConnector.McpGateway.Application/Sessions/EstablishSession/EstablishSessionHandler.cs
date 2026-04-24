using ClaudeConnector.McpGateway.Application.Abstractions.Auditing;
using ClaudeConnector.McpGateway.Application.Abstractions.Platform;
using ClaudeConnector.McpGateway.Application.Abstractions.Security;
using ClaudeConnector.McpGateway.Application.Common.Results;
using ClaudeConnector.McpGateway.Application.Identity.EvaluateTenantIdentityConfiguration;
using ClaudeConnector.McpGateway.Domain.Errors;
using ClaudeConnector.McpGateway.Domain.Identity;
using ClaudeConnector.McpGateway.Domain.Sessions;
using ClaudeConnector.McpGateway.Domain.Tenancy;

namespace ClaudeConnector.McpGateway.Application.Sessions.EstablishSession;

public sealed class EstablishSessionHandler(
    ICanonicalTokenValidator canonicalTokenValidator,
    ITenantConfigurationReader tenantConfigurationReader,
    EvaluateTenantIdentityConfigurationHandler evaluateTenantIdentityConfigurationHandler,
    IAuditSink auditSink,
    TimeProvider timeProvider)
{
    public async Task<OperationResult<EstablishSessionResult>> HandleAsync(
        EstablishSessionRequest request,
        CancellationToken cancellationToken)
    {
        TokenValidationResult tokenValidation = await canonicalTokenValidator.ValidateAsync(request.BearerToken, cancellationToken);
        if (!tokenValidation.Succeeded || tokenValidation.Token is null)
        {
            await auditSink.WriteAsync(
                new AuditRecord(
                    "TokenRejected",
                    "Failure",
                    request.CorrelationId,
                    DetailCode: tokenValidation.ErrorCode?.ToString(),
                    FailureCategory: tokenValidation.ErrorCode?.ToString()),
                cancellationToken);

            return OperationResult<EstablishSessionResult>.Failure(
                tokenValidation.ErrorCode ?? GatewayErrorCode.AuthenticationFailed,
                tokenValidation.Message,
                401);
        }

        TenantContext tenantContext = TenantContext.Create(tokenValidation.Token, request.CorrelationId);
        TenantRecord? tenant = await tenantConfigurationReader.GetTenantAsync(tenantContext.CompanyId, cancellationToken);
        if (tenant is null)
        {
            return await DenyAsync(GatewayErrorCode.TenantContextInvalid, "Tenant configuration was not found.");
        }

        if (tenant.Status is not TenantStatus.Active)
        {
            return await DenyAsync(GatewayErrorCode.AuthorizationDenied, $"Tenant is not active ({tenant.Status}).");
        }

        if (request.Origin is not null
            && tenant.AllowedOrigins.Count > 0
            && !tenant.AllowedOrigins.Contains(request.Origin, StringComparer.OrdinalIgnoreCase))
        {
            return await DenyAsync(GatewayErrorCode.AuthorizationDenied, "Origin is not allowed for this tenant.");
        }

        OperationResult<TenantIdentityEvaluationResult> identityEvaluation =
            await evaluateTenantIdentityConfigurationHandler.HandleAsync(
                tenantContext.CompanyId,
                tokenValidation.Token.AuthSource,
                tokenValidation.Token.Issuer,
                cancellationToken);

        if (!identityEvaluation.Succeeded || identityEvaluation.Value is null)
        {
            return await DenyAsync(
                identityEvaluation.ErrorCode ?? GatewayErrorCode.AuthorizationDenied,
                identityEvaluation.Message,
                identityEvaluation.Value);
        }

        UserIdentity identity = UserIdentity.FromToken(tokenValidation.Token);
        McpSession session = McpSession.OpenActive(tenantContext, identity, request.ClientId, request.CorrelationId, timeProvider);

        await auditSink.WriteAsync(
            new AuditRecord(
                "TokenValidated",
                "Success",
                request.CorrelationId,
                tenant.CompanyId,
                identity.UserId,
                session.SessionId,
                "session_established",
                tokenValidation.Token.AuthSource,
                identityEvaluation.Value.Configuration.Mode.ToString(),
                identityEvaluation.Value.Configuration.TrustStatus.ToString()),
            cancellationToken);

        return OperationResult<EstablishSessionResult>.Success(new EstablishSessionResult(session, tenant, identityEvaluation.Value));

        async Task<OperationResult<EstablishSessionResult>> DenyAsync(
            GatewayErrorCode code,
            string message,
            TenantIdentityEvaluationResult? evaluation = null)
        {
            await auditSink.WriteAsync(
                new AuditRecord(
                    "AuthorizationDenied",
                    "Denied",
                    request.CorrelationId,
                    tenantContext.CompanyId,
                    tenantContext.UserId,
                    DetailCode: code.ToString(),
                    AuthSource: tokenValidation.Token.AuthSource,
                    AuthMode: evaluation?.Configuration.Mode.ToString(),
                    TrustStatus: evaluation?.Configuration.TrustStatus.ToString(),
                    FailureCategory: code.ToString()),
                cancellationToken);

            return OperationResult<EstablishSessionResult>.Failure(code, message, 403);
        }
    }
}
