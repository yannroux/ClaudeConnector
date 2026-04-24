using ClaudeConnector.McpGateway.Domain.Identity;

namespace ClaudeConnector.McpGateway.Application.Abstractions.Platform;

public interface ITenantIdentityConfigurationReader
{
    Task<TenantIdentityConfiguration?> GetConfigurationAsync(string companyId, CancellationToken cancellationToken);
}
