using System.Text.Json;
using ClaudeConnector.McpGateway.Application.Sessions.EstablishSession;
using ClaudeConnector.McpGateway.Application.Common.Results;
using ClaudeConnector.McpGateway.Application.Operations;
using ClaudeConnector.McpGateway.Domain.Errors;
using ClaudeConnector.McpGateway.Host.Authentication;
using ClaudeConnector.McpGateway.Host.Observability;

namespace ClaudeConnector.McpGateway.Host.Mcp.Protocol;

public sealed class McpGatewaySessionMiddleware(RequestDelegate next)
{
    public const string SessionItemKey = "McpGatewaySession";

    public async Task InvokeAsync(
        HttpContext context,
        EstablishSessionHandler establishSessionHandler,
        HealthSnapshotService healthSnapshotService)
    {
        if (!context.Request.Path.StartsWithSegments("/mcp", StringComparison.OrdinalIgnoreCase))
        {
            await next(context);
            return;
        }

        if (!HttpMethods.IsGet(context.Request.Method)
            && !HttpMethods.IsPost(context.Request.Method)
            && !HttpMethods.IsDelete(context.Request.Method))
        {
            await next(context);
            return;
        }

        Domain.Operations.HealthSnapshot snapshot = await healthSnapshotService.GetSnapshotAsync(context.RequestAborted);
        if (!snapshot.Ready)
        {
            CanonicalTokenEvents.OnRequestRejected(context, GatewayErrorCode.ServiceUnavailable);
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            await context.Response.WriteAsJsonAsync(
                new
                {
                    error = new
                    {
                        code = McpErrorCatalog.ToConnectorCode(GatewayErrorCode.ServiceUnavailable),
                        message = McpErrorCatalog.ToConnectorMessage(
                            GatewayErrorCode.ServiceUnavailable,
                            "Gateway is not ready to accept protected traffic.")
                    }
                },
                context.RequestAborted);
            return;
        }

        string correlationId = context.Items[CorrelationMiddleware.CorrelationHeaderName]?.ToString()
            ?? context.TraceIdentifier;

        OperationResult<EstablishSessionResult> establishSession = await establishSessionHandler.HandleAsync(
            new EstablishSessionRequest(
                context.Request.Headers.Authorization.ToString(),
                await ResolveClientIdAsync(context),
                context.Request.Headers.Origin.FirstOrDefault(),
                correlationId),
            context.RequestAborted);

        if (!establishSession.Succeeded || establishSession.Value is null)
        {
            GatewayErrorCode errorCode = establishSession.ErrorCode ?? GatewayErrorCode.AuthenticationFailed;
            CanonicalTokenEvents.OnAuthenticationFailed(context, errorCode);
            context.Response.StatusCode = establishSession.StatusCode;
            await context.Response.WriteAsJsonAsync(
                new
                {
                    error = new
                    {
                        code = McpErrorCatalog.ToConnectorCode(errorCode),
                        message = McpErrorCatalog.ToConnectorMessage(errorCode, establishSession.Message)
                    }
                },
                context.RequestAborted);
            return;
        }

        context.Items[SessionItemKey] = establishSession.Value;
        CanonicalTokenEvents.OnSessionEstablished(context, establishSession.Value);
        await next(context);
    }

    private const int MaxClientIdLength = 256;

    private static async Task<string?> ResolveClientIdAsync(HttpContext context)
    {
        string? headerClientId = context.Request.Headers["X-Client-Id"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(headerClientId))
        {
            return headerClientId.Length > MaxClientIdLength
                ? headerClientId[..MaxClientIdLength]
                : headerClientId;
        }

        if (!HttpMethods.IsPost(context.Request.Method))
        {
            return null;
        }

        context.Request.EnableBuffering(bufferLimit: 1024 * 256); // 256 KB max for client ID extraction

        try
        {
            if (context.Request.Body.CanSeek)
            {
                context.Request.Body.Position = 0;
            }

            JsonDocumentOptions jsonOptions = new() { MaxDepth = 16 };
            using JsonDocument document = await JsonDocument.ParseAsync(context.Request.Body, jsonOptions, context.RequestAborted);

            if (document.RootElement.TryGetProperty("method", out JsonElement methodElement)
                && string.Equals(methodElement.GetString(), "initialize", StringComparison.OrdinalIgnoreCase)
                && document.RootElement.TryGetProperty("params", out JsonElement parametersElement)
                && parametersElement.TryGetProperty("clientInfo", out JsonElement clientInfoElement)
                && clientInfoElement.TryGetProperty("name", out JsonElement nameElement))
            {
                string? name = nameElement.GetString();
                if (name is not null && name.Length > MaxClientIdLength)
                {
                    name = name[..MaxClientIdLength];
                }
                return name;
            }
        }
        catch (JsonException)
        {
            // Let the SDK or downstream request handling return the protocol-level payload error.
        }
        finally
        {
            if (context.Request.Body.CanSeek)
            {
                context.Request.Body.Position = 0;
            }
        }

        return null;
    }
}
