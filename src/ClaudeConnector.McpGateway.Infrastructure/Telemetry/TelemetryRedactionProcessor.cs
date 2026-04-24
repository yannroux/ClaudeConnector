using System.Diagnostics;
using OpenTelemetry;

namespace ClaudeConnector.McpGateway.Infrastructure.Telemetry;

public sealed class TelemetryRedactionProcessor : BaseProcessor<Activity>
{
    private static readonly string[] SensitiveKeyFragments =
    [
        "authorization",
        "token",
        "secret",
        "signingkey"
    ];

    public override void OnEnd(Activity data)
    {
        foreach (KeyValuePair<string, string?> tag in data.Tags.ToArray())
        {
            if (IsSensitiveKey(tag.Key))
            {
                data.SetTag(tag.Key, "[redacted]");
            }
        }
    }

    public static bool IsTelemetrySafeIdentifier(string key) =>
        key.StartsWith("gateway.", StringComparison.OrdinalIgnoreCase)
        || key.StartsWith("http.", StringComparison.OrdinalIgnoreCase);

    public static string RedactValue(string key, string? value) =>
        IsSensitiveKey(key)
            ? "[redacted]"
            : value ?? string.Empty;

    public static bool IsSensitiveKey(string key) =>
        SensitiveKeyFragments.Any(fragment => key.Contains(fragment, StringComparison.OrdinalIgnoreCase));
}
