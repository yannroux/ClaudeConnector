using ClaudeConnector.McpGateway.Application.Abstractions.Platform;
using ClaudeConnector.McpGateway.Application.Common.Results;
using ClaudeConnector.McpGateway.Domain.Errors;

namespace ClaudeConnector.McpGateway.Application.Identity.EvaluateTenantIdentityConfiguration;

public sealed class EvaluateTenantIdentityConfigurationHandler(
    ITenantIdentityConfigurationReader tenantIdentityConfigurationReader)
{
    public async Task<OperationResult<TenantIdentityEvaluationResult>> HandleAsync(
        string companyId,
        string authSource,
        string canonicalIssuer,
        CancellationToken cancellationToken)
    {
        Domain.Identity.TenantIdentityConfiguration? configuration =
            await tenantIdentityConfigurationReader.GetConfigurationAsync(companyId, cancellationToken);

        if (configuration is null)
        {
            return OperationResult<TenantIdentityEvaluationResult>.Failure(
                GatewayErrorCode.TenantContextInvalid,
                "Tenant identity configuration was not found.",
                403);
        }

        if (!configuration.TrustIsReady)
        {
            return OperationResult<TenantIdentityEvaluationResult>.Failure(
                GatewayErrorCode.AuthorizationDenied,
                "Tenant identity configuration is not ready for canonical access.",
                403);
        }

        if (!string.Equals(configuration.CanonicalIssuer, canonicalIssuer, StringComparison.OrdinalIgnoreCase))
        {
            return OperationResult<TenantIdentityEvaluationResult>.Failure(
                GatewayErrorCode.TenantContextInvalid,
                "Canonical token issuer does not match tenant identity configuration.",
                403);
        }

        if (!configuration.MatchesAuthSource(authSource))
        {
            return OperationResult<TenantIdentityEvaluationResult>.Failure(
                GatewayErrorCode.TenantContextInvalid,
                "Canonical token auth source does not match tenant identity configuration.",
                403);
        }

        return OperationResult<TenantIdentityEvaluationResult>.Success(
            new TenantIdentityEvaluationResult(configuration, authSource));
    }
}
