using ClaudeConnector.McpGateway.Application.Operations;

namespace ClaudeConnector.McpGateway.Host.Endpoints;

public static class HealthEndpoints
{
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/health/live", static () => Results.Ok(new { status = "live" }));

        endpoints.MapGet("/health/startup", async (HealthSnapshotService healthSnapshotService, CancellationToken cancellationToken) =>
        {
            Domain.Operations.HealthSnapshot snapshot = await healthSnapshotService.GetSnapshotAsync(cancellationToken);
            return Results.Json(
                new
                {
                    status = snapshot.StartupComplete ? "startup-complete" : "starting",
                    startupComplete = snapshot.StartupComplete
                },
                statusCode: snapshot.StartupComplete ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable);
        });

        endpoints.MapGet("/health/ready", async (HealthSnapshotService healthSnapshotService, CancellationToken cancellationToken) =>
        {
            Domain.Operations.HealthSnapshot snapshot = await healthSnapshotService.GetSnapshotAsync(cancellationToken);
            return Results.Json(
                new
                {
                    status = snapshot.Ready ? "ready" : "not-ready",
                    ready = snapshot.Ready
                },
                statusCode: snapshot.Ready ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable);
        });

        return endpoints;
    }
}
