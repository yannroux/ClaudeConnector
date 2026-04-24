using System.Collections.Concurrent;
using ClaudeConnector.McpGateway.Domain.Identity;

namespace ClaudeConnector.McpGateway.Infrastructure.Caching;

public sealed class TenantIdentityConfigurationCache(TimeProvider timeProvider)
{
    private static readonly TimeSpan CacheLifetime = TimeSpan.FromMinutes(5);
    private readonly ConcurrentDictionary<string, CacheEntry> entries = new(StringComparer.OrdinalIgnoreCase);

    public bool TryGet(string companyId, out TenantIdentityConfiguration? configuration)
    {
        configuration = null;

        if (!entries.TryGetValue(companyId, out CacheEntry? entry))
        {
            return false;
        }

        if (entry.ExpiresAtUtc <= timeProvider.GetUtcNow())
        {
            entries.TryRemove(companyId, out _);
            return false;
        }

        configuration = entry.Configuration;
        return true;
    }

    public void Set(TenantIdentityConfiguration configuration)
    {
        entries[configuration.CompanyId] = new CacheEntry(
            configuration,
            timeProvider.GetUtcNow().Add(CacheLifetime));
    }

    private sealed record CacheEntry(
        TenantIdentityConfiguration Configuration,
        DateTimeOffset ExpiresAtUtc);
}
