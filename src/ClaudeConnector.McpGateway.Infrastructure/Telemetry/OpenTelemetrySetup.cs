using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace ClaudeConnector.McpGateway.Infrastructure.Telemetry;

public static class OpenTelemetrySetup
{
    public const string ActivitySourceName = "ClaudeConnector.McpGateway";
    public const string MeterName = "ClaudeConnector.McpGateway";

    public static IServiceCollection AddGatewayTelemetry(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOpenTelemetry()
            .WithMetrics(builder =>
            {
                builder.AddMeter(MeterName);
            })
            .WithTracing(builder =>
            {
                builder.AddSource(ActivitySourceName);
                builder.AddProcessor(new TelemetryRedactionProcessor());

                if (configuration.GetValue<bool?>("Telemetry:EnableConsoleExporter") ?? true)
                {
                    builder.AddConsoleExporter();
                }
            });

        return services;
    }
}
