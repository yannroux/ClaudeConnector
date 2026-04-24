using System.Diagnostics;
using System.Text.RegularExpressions;

namespace ClaudeConnector.McpGateway.Host.Observability;

public sealed partial class CorrelationMiddleware(RequestDelegate next)
{
    public const string CorrelationHeaderName = "X-Correlation-Id";
    private const int MaxCorrelationIdLength = 128;

    [GeneratedRegex(@"^[a-zA-Z0-9\-_.:]+$", RegexOptions.Compiled)]
    private static partial Regex SafeCorrelationIdPattern();

    public async Task InvokeAsync(HttpContext context)
    {
        string? headerValue = context.Request.Headers[CorrelationHeaderName].FirstOrDefault();
        string correlationId = IsSafeCorrelationId(headerValue)
            ? headerValue!
            : context.TraceIdentifier;

        context.Items[CorrelationHeaderName] = correlationId;
        context.Response.Headers[CorrelationHeaderName] = correlationId;
        Activity.Current?.SetTag(TelemetryTags.CorrelationId, correlationId);
        Activity.Current?.SetTag(TelemetryTags.RequestPath, context.Request.Path.Value);

        await next(context);
    }

    private static bool IsSafeCorrelationId(string? value) =>
        !string.IsNullOrWhiteSpace(value)
        && value.Length <= MaxCorrelationIdLength
        && SafeCorrelationIdPattern().IsMatch(value);
}
