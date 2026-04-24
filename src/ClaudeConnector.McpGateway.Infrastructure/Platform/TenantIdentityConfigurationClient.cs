using System.Globalization;
using ClaudeConnector.McpGateway.Application.Abstractions.Platform;
using ClaudeConnector.McpGateway.Domain.Identity;
using ClaudeConnector.McpGateway.Infrastructure.Caching;
using Microsoft.Extensions.Configuration;

namespace ClaudeConnector.McpGateway.Infrastructure.Platform;

public sealed class TenantIdentityConfigurationClient(
    HttpClient httpClient,
    IConfiguration configuration,
    TenantIdentityConfigurationCache cache) : ITenantIdentityConfigurationReader
{
    public Task<TenantIdentityConfiguration?> GetConfigurationAsync(string companyId, CancellationToken cancellationToken)
    {
        _ = httpClient;

        if (cache.TryGet(companyId, out TenantIdentityConfiguration? cached))
        {
            return Task.FromResult<TenantIdentityConfiguration?>(cached);
        }

        List<TenantSettings> tenants = configuration.GetSection("PlatformDependencies:Tenants").Get<List<TenantSettings>>() ?? [];
        TenantSettings? tenant = tenants.FirstOrDefault(candidate =>
            string.Equals(candidate.CompanyId, companyId, StringComparison.OrdinalIgnoreCase));

        if (tenant is null)
        {
            return Task.FromResult<TenantIdentityConfiguration?>(null);
        }

        TenantIdentityConfiguration result = new(
            tenant.CompanyId,
            Enum.TryParse<TenantIdentityMode>(tenant.AuthMode, true, out TenantIdentityMode mode)
                ? mode
                : TenantIdentityMode.SaaSManaged,
            tenant.FederationProvider,
            Enum.TryParse<TrustStatus>(tenant.TrustStatus, true, out TrustStatus trustStatus)
                ? trustStatus
                : TrustStatus.Ready,
            string.IsNullOrWhiteSpace(tenant.CanonicalIssuer)
                ? configuration["Authentication:Issuer"] ?? string.Empty
                : tenant.CanonicalIssuer,
            TryParseTimestamp(tenant.LastValidatedUtc));

        cache.Set(result);
        return Task.FromResult<TenantIdentityConfiguration?>(result);
    }

    private static DateTimeOffset? TryParseTimestamp(string? value)
    {
        if (DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset parsed))
        {
            return parsed;
        }

        return null;
    }

    private sealed class TenantSettings
    {
        public string CompanyId { get; set; } = string.Empty;

        public string AuthMode { get; set; } = "SaaSManaged";

        public string? FederationProvider { get; set; }

        public string TrustStatus { get; set; } = "Ready";

        public string? CanonicalIssuer { get; set; }

        public string? LastValidatedUtc { get; set; }
    }
}
