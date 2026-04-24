using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using ClaudeConnector.McpGateway.Application.Abstractions.Auditing;
using ClaudeConnector.McpGateway.Application.Abstractions.Operations;
using ClaudeConnector.McpGateway.Application.Abstractions.Platform;
using ClaudeConnector.McpGateway.Application.Abstractions.Throttling;
using ClaudeConnector.McpGateway.Domain.Capabilities;
using ClaudeConnector.McpGateway.Domain.Identity;
using ClaudeConnector.McpGateway.Domain.Tenancy;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;

namespace ClaudeConnector.McpGateway.PerformanceTests;

public sealed class ScenarioBootstrap : WebApplicationFactory<Program>
{
    public const string Issuer = "https://auth.performance.local";
    public const string Audience = "claud4data-mcp-gateway";
    public const string SigningKey = "performance-test-signing-key-1234567";

    private readonly PerformancePlatformServices platformServices = new();

    public void SetPlatformDependenciesAvailable(bool available) => platformServices.IsAvailable = available;

    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, configBuilder) =>
        {
            configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Authentication:Issuer"] = Issuer,
                ["Authentication:Audience"] = Audience,
                ["Authentication:SigningKey"] = SigningKey
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<ITenantConfigurationReader>();
            services.RemoveAll<IPlatformDependencyAvailability>();
            services.RemoveAll<ITenantIdentityConfigurationReader>();
            services.RemoveAll<IEntitlementReader>();
            services.RemoveAll<IAuditSink>();
            services.RemoveAll<ITenantRateLimiter>();

            services.AddSingleton(platformServices);
            services.AddSingleton<IPlatformDependencyAvailability>(static provider => provider.GetRequiredService<PerformancePlatformServices>());
            services.AddSingleton<ITenantConfigurationReader>(static provider => provider.GetRequiredService<PerformancePlatformServices>());
            services.AddSingleton<ITenantIdentityConfigurationReader>(static provider => provider.GetRequiredService<PerformancePlatformServices>());
            services.AddSingleton<IEntitlementReader>(static provider => provider.GetRequiredService<PerformancePlatformServices>());
            services.AddSingleton<IAuditSink>(static provider => provider.GetRequiredService<PerformancePlatformServices>());
            services.AddSingleton<ITenantRateLimiter>(static provider => provider.GetRequiredService<PerformancePlatformServices>());
        });
    }

    public static string CreateToken(string companyId = "company-123", string userId = "user-123")
        => CreateToken(companyId, userId, "SaaSManaged");

    public static string CreateToken(string companyId, string userId, string authSource)
    {
        SigningCredentials signingCredentials = new(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey)),
            SecurityAlgorithms.HmacSha256);

        JwtSecurityToken token = new(
            issuer: Issuer,
            audience: Audience,
            claims:
            [
                new Claim("companyId", companyId),
                new Claim("userId", userId),
                new Claim("sub", userId),
                new Claim("jti", Guid.NewGuid().ToString("N")),
                new Claim("authSource", authSource),
                new Claim("scope", "capabilities.read")
            ],
            notBefore: DateTime.UtcNow.AddMinutes(-1),
            expires: DateTime.UtcNow.AddMinutes(15),
            signingCredentials: signingCredentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private sealed class PerformancePlatformServices :
        ITenantConfigurationReader,
        IPlatformDependencyAvailability,
        ITenantIdentityConfigurationReader,
        IEntitlementReader,
        IAuditSink,
        ITenantRateLimiter
    {
        private readonly Dictionary<string, TenantRecord> tenants = new(StringComparer.OrdinalIgnoreCase)
        {
            ["company-123"] = new("company-123", "Contoso", TenantStatus.Active, "SaaSManaged", ["https://claude.ai"]),
            ["company-federated"] = new("company-federated", "Fabrikam", TenantStatus.Active, "Federated", ["https://claude.ai"])
        };

        private readonly Dictionary<string, TenantIdentityConfiguration> identityConfigurations = new(StringComparer.OrdinalIgnoreCase)
        {
            ["company-123"] = new("company-123", TenantIdentityMode.SaaSManaged, null, TrustStatus.Ready, Issuer, DateTimeOffset.UtcNow),
            ["company-federated"] = new("company-federated", TenantIdentityMode.Federated, "entra-fabrikam", TrustStatus.Ready, Issuer, DateTimeOffset.UtcNow)
        };

        private readonly Dictionary<string, IReadOnlyCollection<CapabilityDescriptor>> entitlements = new(StringComparer.OrdinalIgnoreCase)
        {
            ["company-123"] =
            [
                new CapabilityDescriptor("tenant.echo", "Echoes a tenant-safe message.", ["capabilities.read"], true, 2),
                new CapabilityDescriptor("tenant.health", "Returns tenant-safe session health information.", ["capabilities.read"], true, 2)
            ],
            ["company-federated"] =
            [
                new CapabilityDescriptor("tenant.echo", "Echoes a tenant-safe message.", ["capabilities.read"], true, 2),
                new CapabilityDescriptor("tenant.health", "Returns tenant-safe session health information.", ["capabilities.read"], true, 2)
            ]
        };

        public bool IsAvailable { get; set; } = true;

        public Task<TenantRecord?> GetTenantAsync(string companyId, CancellationToken cancellationToken)
            => Task.FromResult(tenants.TryGetValue(companyId, out TenantRecord? tenant) ? tenant : null);

        public Task<TenantIdentityConfiguration?> GetConfigurationAsync(string companyId, CancellationToken cancellationToken)
            => Task.FromResult(identityConfigurations.TryGetValue(companyId, out TenantIdentityConfiguration? configuration) ? configuration : null);

        public Task<IReadOnlyCollection<CapabilityDescriptor>> GetCapabilitiesAsync(string companyId, CancellationToken cancellationToken)
            => Task.FromResult(entitlements.TryGetValue(companyId, out IReadOnlyCollection<CapabilityDescriptor>? capabilities) ? capabilities : Array.Empty<CapabilityDescriptor>());

        public Task WriteAsync(AuditRecord auditRecord, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<RateLimitLease> AcquireAsync(TenantContext tenantContext, string capabilityName, int concurrencyLimit, CancellationToken cancellationToken)
            => Task.FromResult(RateLimitLease.Granted(new NoopAsyncDisposable()));

        private sealed class NoopAsyncDisposable : IAsyncDisposable
        {
            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }
}
