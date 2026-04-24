using ClaudeConnector.McpGateway.Application.Abstractions.Operations;
using Microsoft.Extensions.Configuration;

namespace ClaudeConnector.McpGateway.Infrastructure.Health;

public sealed class TokenMetadataHealthCheck(IConfiguration configuration) : IDependencyReadinessProbe
{
    public string Name => "token_metadata";

    public Task<DependencyReadiness> EvaluateAsync(CancellationToken cancellationToken)
    {
        bool ready =
            !string.IsNullOrWhiteSpace(configuration["Authentication:Issuer"])
            && !string.IsNullOrWhiteSpace(configuration["Authentication:Audience"])
            && !string.IsNullOrWhiteSpace(configuration["Authentication:SigningKey"]);

        return Task.FromResult(new DependencyReadiness(
            Name,
            ready,
            ready ? "healthy" : "missing_configuration"));
    }
}
