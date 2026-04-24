using System.Collections.Concurrent;
using ClaudeConnector.McpGateway.Application.Abstractions.Throttling;
using ClaudeConnector.McpGateway.Domain.Tenancy;

namespace ClaudeConnector.McpGateway.Infrastructure.Throttling;

/// <summary>
/// In-memory per-tenant concurrency limiter using SemaphoreSlim.
/// Limits are enforced per process instance only. In a multi-replica deployment
/// (e.g. Kubernetes with replicas > 1), each pod enforces limits independently,
/// so the effective cluster-wide concurrency is (limit * replica count).
/// Replace with a Redis-backed implementation for true distributed rate limiting.
/// </summary>
public sealed class InMemoryTenantRateLimiter : ITenantRateLimiter
{
    private readonly ConcurrentDictionary<string, SemaphoreSlim> semaphoreRegistry = new(StringComparer.OrdinalIgnoreCase);

    public async Task<RateLimitLease> AcquireAsync(
        TenantContext tenantContext,
        string capabilityName,
        int concurrencyLimit,
        CancellationToken cancellationToken)
    {
        string key = $"{tenantContext.CompanyId}:{capabilityName}";
        SemaphoreSlim semaphore = semaphoreRegistry.GetOrAdd(key, _ => new SemaphoreSlim(concurrencyLimit, concurrencyLimit));

        bool acquired = await semaphore.WaitAsync(TimeSpan.Zero, cancellationToken);
        return acquired
            ? RateLimitLease.Granted(new Releaser(semaphore))
            : RateLimitLease.Denied();
    }

    private sealed class Releaser(SemaphoreSlim semaphore) : IAsyncDisposable
    {
        public ValueTask DisposeAsync()
        {
            semaphore.Release();
            return ValueTask.CompletedTask;
        }
    }
}
