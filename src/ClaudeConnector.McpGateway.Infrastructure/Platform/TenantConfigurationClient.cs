using ClaudeConnector.McpGateway.Application.Abstractions.Platform;
using ClaudeConnector.McpGateway.Domain.Tenancy;
using Microsoft.Extensions.Configuration;

namespace ClaudeConnector.McpGateway.Infrastructure.Platform;

public sealed class TenantConfigurationClient(
    HttpClient httpClient,
    IConfiguration configuration) : ITenantConfigurationReader
{
    public Task<TenantRecord?> GetTenantAsync(string companyId, CancellationToken cancellationToken)
    {
        List<TenantSettings> tenants = configuration.GetSection("PlatformDependencies:Tenants").Get<List<TenantSettings>>() ?? [];
        TenantSettings? tenant = tenants.FirstOrDefault(candidate =>
            string.Equals(candidate.CompanyId, companyId, StringComparison.OrdinalIgnoreCase));

        TenantRecord? result = tenant is null
            ? null
            : new TenantRecord(
                tenant.CompanyId,
                tenant.DisplayName,
                Enum.TryParse<TenantStatus>(tenant.Status, true, out TenantStatus status) ? status : TenantStatus.PendingOnboarding,
                tenant.AuthMode,
                tenant.AllowedOrigins);

        return Task.FromResult(result);
    }

    private sealed class TenantSettings
    {
        public string CompanyId { get; set; } = string.Empty;

        public string DisplayName { get; set; } = string.Empty;

        public string Status { get; set; } = "Active";

        public string AuthMode { get; set; } = "SaaSManaged";

        public List<string> AllowedOrigins { get; set; } = [];
    }
}
