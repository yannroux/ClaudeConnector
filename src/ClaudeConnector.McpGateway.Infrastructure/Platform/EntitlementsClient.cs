using ClaudeConnector.McpGateway.Application.Abstractions.Platform;
using ClaudeConnector.McpGateway.Domain.Capabilities;
using Microsoft.Extensions.Configuration;

namespace ClaudeConnector.McpGateway.Infrastructure.Platform;

public sealed class EntitlementsClient(
    HttpClient httpClient,
    IConfiguration configuration) : IEntitlementReader
{
    public Task<IReadOnlyCollection<CapabilityDescriptor>> GetCapabilitiesAsync(string companyId, CancellationToken cancellationToken)
    {
        List<TenantSettings> tenants = configuration.GetSection("PlatformDependencies:Tenants").Get<List<TenantSettings>>() ?? [];
        TenantSettings? tenant = tenants.FirstOrDefault(candidate =>
            string.Equals(candidate.CompanyId, companyId, StringComparison.OrdinalIgnoreCase));

        IReadOnlyCollection<CapabilityDescriptor> result = tenant?.Capabilities
            .Select(static capability => new CapabilityDescriptor(
                capability.Name,
                capability.Description,
                capability.RequiredScopes,
                capability.Enabled,
                capability.ConcurrencyLimit))
            .ToArray()
            ?? [];

        return Task.FromResult(result);
    }

    private sealed class TenantSettings
    {
        public string CompanyId { get; set; } = string.Empty;

        public List<CapabilitySettings> Capabilities { get; set; } = [];
    }

    private sealed class CapabilitySettings
    {
        public string Name { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public List<string> RequiredScopes { get; set; } = [];

        public bool Enabled { get; set; } = true;

        public int? ConcurrencyLimit { get; set; }
    }
}
