using ClaudeConnector.McpGateway.Domain.Tenancy;

namespace ClaudeConnector.McpGateway.Application.Abstractions.Platform;

public interface ITenantConfigurationReader
{
    Task<TenantRecord?> GetTenantAsync(string companyId, CancellationToken cancellationToken);
}

public sealed record TenantRecord(
    string CompanyId,
    string DisplayName,
    TenantStatus Status,
    string AuthMode,
    IReadOnlyCollection<string> AllowedOrigins);
