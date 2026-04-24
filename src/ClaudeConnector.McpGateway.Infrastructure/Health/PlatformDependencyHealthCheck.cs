using ClaudeConnector.McpGateway.Application.Abstractions.Operations;
using Microsoft.Extensions.Configuration;

namespace ClaudeConnector.McpGateway.Infrastructure.Health;

public sealed class PlatformDependencyHealthCheck(
    IConfiguration configuration,
    IEnumerable<IPlatformDependencyAvailability> dependencyAvailabilities) : IDependencyReadinessProbe
{
    public string Name => "platform_dependencies";

    public Task<DependencyReadiness> EvaluateAsync(CancellationToken cancellationToken)
    {
        bool ready = dependencyAvailabilities.Any()
            ? dependencyAvailabilities.All(static dependency => dependency.IsAvailable)
            : HasConfiguredDependencies();

        return Task.FromResult(new DependencyReadiness(
            Name,
            ready,
            ready ? "healthy" : "dependency_unavailable"));
    }

    private bool HasConfiguredDependencies()
    {
        IConfigurationSection tenants = configuration.GetSection("PlatformDependencies:Tenants");

        return tenants.GetChildren().Any()
            || !string.IsNullOrWhiteSpace(configuration["PlatformDependencies:TenantConfigBaseUrl"])
            || !string.IsNullOrWhiteSpace(configuration["PlatformDependencies:EntitlementsBaseUrl"]);
    }
}
