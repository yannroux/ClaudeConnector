using ClaudeConnector.McpGateway.Domain.Tenancy;

namespace ClaudeConnector.McpGateway.Application.Abstractions.Throttling;

public interface ITenantRateLimiter
{
    Task<RateLimitLease> AcquireAsync(
        TenantContext tenantContext,
        string capabilityName,
        int concurrencyLimit,
        CancellationToken cancellationToken);
}

public sealed class RateLimitLease(bool acquired, IAsyncDisposable? releaser = null) : IAsyncDisposable
{
    public bool Acquired { get; } = acquired;

    public static RateLimitLease Denied() => new(false);

    public static RateLimitLease Granted(IAsyncDisposable releaser) => new(true, releaser);

    public async ValueTask DisposeAsync()
    {
        if (releaser is not null)
        {
            await releaser.DisposeAsync();
        }
    }
}
