using System.Text.Json;
using ClaudeConnector.McpGateway.Application.Abstractions.Auditing;
using ClaudeConnector.McpGateway.Application.Abstractions.Platform;
using ClaudeConnector.McpGateway.Application.Abstractions.Throttling;
using ClaudeConnector.McpGateway.Application.Common.Results;
using ClaudeConnector.McpGateway.Domain.Capabilities;
using ClaudeConnector.McpGateway.Domain.Errors;

namespace ClaudeConnector.McpGateway.Application.Capabilities.InvokeCapability;

public sealed class InvokeCapabilityHandler(
    IEntitlementReader entitlementReader,
    ITenantRateLimiter tenantRateLimiter,
    IAuditSink auditSink,
    TimeProvider timeProvider)
{
    public async Task<OperationResult<InvocationResult>> HandleAsync(
        InvokeCapabilityCommand command,
        CancellationToken cancellationToken)
    {
        IReadOnlyCollection<CapabilityDescriptor> capabilities =
            await entitlementReader.GetCapabilitiesAsync(command.Session.TenantContext.CompanyId, cancellationToken);

        CapabilityDescriptor? capability = capabilities.FirstOrDefault(cap =>
            string.Equals(cap.Name, command.CapabilityName, StringComparison.OrdinalIgnoreCase));

        if (capability is null)
        {
            return OperationResult<InvocationResult>.Failure(
                GatewayErrorCode.AuthorizationDenied,
                "Capability is not entitled for this tenant.",
                403);
        }

        if (!capability.Enabled)
        {
            return OperationResult<InvocationResult>.Failure(
                GatewayErrorCode.CapabilityUnavailable,
                "Capability is currently unavailable.",
                503);
        }

        if (!command.Session.TenantContext.HasRequiredScopes(capability.RequiredScopes))
        {
            return OperationResult<InvocationResult>.Failure(
                GatewayErrorCode.AuthorizationDenied,
                "Required capability scope is missing.",
                403);
        }

        await using RateLimitLease lease = await tenantRateLimiter.AcquireAsync(
            command.Session.TenantContext,
            capability.Name,
            capability.ConcurrencyLimit ?? 1,
            cancellationToken);

        if (!lease.Acquired)
        {
            return OperationResult<InvocationResult>.Failure(
                GatewayErrorCode.ServiceUnavailable,
                "Rate limit exceeded for capability invocation.",
                429);
        }

        CapabilityInvocation invocation = CapabilityInvocation.Begin(
            command.Session.SessionId,
            command.Session.TenantContext.CompanyId,
            command.Session.TenantContext.UserId,
            capability.Name,
            timeProvider);

        object payload = BuildPayload(command, capability.Name);
        CapabilityInvocation completedInvocation = invocation.Complete(timeProvider);

        await auditSink.WriteAsync(
            new AuditRecord(
                "CapabilityInvoked",
                "Success",
                command.Session.CorrelationId,
                command.Session.TenantContext.CompanyId,
                command.Session.TenantContext.UserId,
                command.Session.SessionId,
                capability.Name),
            cancellationToken);

        return OperationResult<InvocationResult>.Success(new InvocationResult(completedInvocation, payload));
    }

    private static object BuildPayload(InvokeCapabilityCommand command, string capabilityName)
    {
        return capabilityName switch
        {
            "tenant.echo" => new
            {
                companyId = command.Session.TenantContext.CompanyId,
                userId = command.Session.TenantContext.UserId,
                message = command.Arguments.TryGetProperty("message", out JsonElement message)
                    ? message.GetString() ?? string.Empty
                    : string.Empty
            },
            "tenant.health" => new
            {
                sessionId = command.Session.SessionId,
                companyId = command.Session.TenantContext.CompanyId,
                userId = command.Session.TenantContext.UserId,
                correlationId = command.Session.CorrelationId
            },
            _ => new
            {
                companyId = command.Session.TenantContext.CompanyId,
                userId = command.Session.TenantContext.UserId
            }
        };
    }
}
