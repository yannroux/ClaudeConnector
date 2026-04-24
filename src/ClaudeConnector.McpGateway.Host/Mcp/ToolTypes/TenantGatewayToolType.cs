using System.ComponentModel;
using ClaudeConnector.McpGateway.Application.Capabilities.InvokeCapability;
using ClaudeConnector.McpGateway.Application.Common.Results;
using ClaudeConnector.McpGateway.Application.Sessions.EstablishSession;
using Microsoft.AspNetCore.Http;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using ClaudeConnector.McpGateway.Host.Mcp.Protocol;

namespace ClaudeConnector.McpGateway.Host.Mcp.ToolTypes;

[McpServerToolType]
public sealed class TenantGatewayToolType(
    InvokeCapabilityHandler invokeCapabilityHandler,
    IHttpContextAccessor httpContextAccessor)
{
    [McpServerTool(
        Name = "tenant.echo",
        Title = "Tenant Echo",
        ReadOnly = true,
        Idempotent = true,
        Destructive = false,
        OpenWorld = false,
        UseStructuredContent = true,
        OutputSchemaType = typeof(TenantEchoResult))]
    [Description("Tenant-safe message to echo back.")]
    public async Task<CallToolResult> TenantEchoAsync(
        [Description("Message to echo back within the authenticated tenant context.")]
        string message,
        CancellationToken cancellationToken)
    {
        return await InvokeAsync("tenant.echo", new { message }, cancellationToken);
    }

    [McpServerTool(
        Name = "tenant.health",
        Title = "Tenant Health",
        ReadOnly = true,
        Idempotent = true,
        Destructive = false,
        OpenWorld = false,
        UseStructuredContent = true,
        OutputSchemaType = typeof(TenantHealthResult))]
    [Description("Returns tenant-scoped health information for the current authenticated request.")]
    public async Task<CallToolResult> TenantHealthAsync(CancellationToken cancellationToken)
    {
        return await InvokeAsync("tenant.health", new { }, cancellationToken);
    }

    private async Task<CallToolResult> InvokeAsync<TArguments>(
        string capabilityName,
        TArguments arguments,
        CancellationToken cancellationToken)
    {
        EstablishSessionResult session = McpGatewayToolSupport.GetSession(httpContextAccessor);
        OperationResult<InvocationResult> invocation = await invokeCapabilityHandler.HandleAsync(
            new InvokeCapabilityCommand(
                session.Session,
                capabilityName,
                McpGatewayToolSupport.SerializeArguments(arguments)),
            cancellationToken);

        return invocation.Succeeded && invocation.Value is not null
            ? McpGatewayToolSupport.ToSuccessResult(invocation.Value.Payload)
            : McpGatewayToolSupport.ToErrorResult(invocation);
    }
    public sealed record TenantEchoResult(string CompanyId, string UserId, string Message);

    public sealed record TenantHealthResult(string SessionId, string CompanyId, string UserId, string CorrelationId);
}
