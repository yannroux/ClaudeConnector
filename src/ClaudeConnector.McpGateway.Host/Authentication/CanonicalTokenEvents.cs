using System.Diagnostics;
using ClaudeConnector.McpGateway.Application.Sessions.EstablishSession;
using ClaudeConnector.McpGateway.Domain.Errors;
using ClaudeConnector.McpGateway.Host.Mcp.Protocol;
using ClaudeConnector.McpGateway.Host.Observability;

namespace ClaudeConnector.McpGateway.Host.Authentication;

internal static class CanonicalTokenEvents
{
    public static void OnAuthenticationFailed(HttpContext context, GatewayErrorCode errorCode) =>
        OnRequestRejected(context, errorCode);

    public static void OnRequestRejected(HttpContext context, GatewayErrorCode errorCode)
    {
        Activity? activity = Activity.Current;
        if (activity is null)
        {
            return;
        }

        activity.SetTag(TelemetryTags.RequestPath, context.Request.Path.Value);
        activity.SetTag(TelemetryTags.FailureCategory, McpErrorCatalog.ToConnectorCode(errorCode));
    }

    public static void OnSessionEstablished(HttpContext context, EstablishSessionResult establishedSession)
    {
        Activity? activity = Activity.Current;
        if (activity is null)
        {
            return;
        }

        activity.SetTag(TelemetryTags.RequestPath, context.Request.Path.Value);
        activity.SetTag(TelemetryTags.CompanyId, establishedSession.Session.TenantContext.CompanyId);
        activity.SetTag(TelemetryTags.UserId, establishedSession.Session.TenantContext.UserId);
        activity.SetTag(TelemetryTags.SessionId, establishedSession.Session.SessionId);
        activity.SetTag(TelemetryTags.CorrelationId, establishedSession.Session.CorrelationId);
        activity.SetTag(TelemetryTags.AuthSource, establishedSession.Session.TenantContext.AuthSource);
        activity.SetTag(TelemetryTags.AuthMode, establishedSession.IdentityEvaluation.Configuration.Mode.ToString());
        activity.SetTag(TelemetryTags.TrustStatus, establishedSession.IdentityEvaluation.Configuration.TrustStatus.ToString());
    }
}
