using System.Text.Json;
using ClaudeConnector.McpGateway.Application.Common.Results;
using ClaudeConnector.McpGateway.Application.Sessions.EstablishSession;
using ClaudeConnector.McpGateway.Domain.Errors;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace ClaudeConnector.McpGateway.Host.Mcp.Protocol;

internal static class McpGatewayToolSupport
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public static EstablishSessionResult GetSession(IServiceProvider? services)
    {
        if (services is null)
        {
            throw new McpProtocolException("authentication_failed: Request services are unavailable.");
        }

        return GetSession(services.GetRequiredService<IHttpContextAccessor>());
    }

    public static EstablishSessionResult GetSession(IHttpContextAccessor httpContextAccessor)
    {
        HttpContext httpContext = httpContextAccessor.HttpContext
            ?? throw new McpProtocolException("authentication_failed: HTTP context is unavailable.");

        if (httpContext.Items.TryGetValue(McpGatewaySessionMiddleware.SessionItemKey, out object? session)
            && session is EstablishSessionResult establishedSession)
        {
            return establishedSession;
        }

        throw new McpProtocolException("authentication_failed: Request was not authenticated.");
    }

    public static McpProtocolException ToProtocolException<T>(OperationResult<T> result) =>
        new(
            $"{McpErrorCatalog.ToConnectorCode(result.ErrorCode ?? GatewayErrorCode.ValidationFailed)}: "
            + McpErrorCatalog.ToConnectorMessage(result.ErrorCode ?? GatewayErrorCode.ValidationFailed, result.Message));

    public static CallToolResult ToErrorResult<T>(OperationResult<T> result)
    {
        GatewayErrorCode errorCode = result.ErrorCode ?? GatewayErrorCode.ValidationFailed;
        string code = McpErrorCatalog.ToConnectorCode(errorCode);
        string message = McpErrorCatalog.ToConnectorMessage(errorCode, result.Message);
        JsonElement errorPayload = JsonSerializer.SerializeToElement(new { code, message }, SerializerOptions);

        return new CallToolResult
        {
            Content =
            [
                new TextContentBlock
                {
                    Text = $"{code}: {message}"
                }
            ],
            StructuredContent = errorPayload,
            IsError = true
        };
    }

    public static CallToolResult ToSuccessResult(object payload)
    {
        JsonElement serializedPayload = JsonSerializer.SerializeToElement(payload, SerializerOptions);

        return new CallToolResult
        {
            Content =
            [
                new TextContentBlock
                {
                    Text = JsonSerializer.Serialize(payload, SerializerOptions)
                }
            ],
            StructuredContent = serializedPayload,
            IsError = false
        };
    }

    public static JsonElement SerializeArguments<T>(T arguments) =>
        JsonSerializer.SerializeToElement(arguments ?? new object(), SerializerOptions);
}
