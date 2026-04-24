using ClaudeConnector.McpGateway.Application.Common.Results;
using Microsoft.AspNetCore.Mvc;

namespace ClaudeConnector.McpGateway.Host.Mcp.Protocol;

public static class McpProblemDetailsFactory
{
    public static ProblemDetails Create<T>(OperationResult<T> result) =>
        new()
        {
            Title = McpErrorCatalog.ToConnectorCode(result.ErrorCode ?? Domain.Errors.GatewayErrorCode.ValidationFailed),
            Detail = result.Message,
            Status = result.StatusCode
        };
}
