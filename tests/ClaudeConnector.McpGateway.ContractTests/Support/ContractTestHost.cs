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

namespace ClaudeConnector.McpGateway.ContractTests.Support;

public sealed class ContractTestHost :
    WebApplicationFactory<Program>,
    ITenantConfigurationReader,
    IPlatformDependencyAvailability,
    ITenantIdentityConfigurationReader,
    IEntitlementReader,
    IAuditSink,
    ITenantRateLimiter
{
    public const string Issuer = "https://auth.contract.local";
    public const string Audience = "claud4data-mcp-gateway";
    public const string SigningKey = "contract-test-signing-key-123456789";

    private readonly Dictionary<string, TenantRecord> tenants = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, TenantIdentityConfiguration> identityConfigurations = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, IReadOnlyCollection<CapabilityDescriptor>> entitlements = new(StringComparer.OrdinalIgnoreCase);

    public ContractTestHost() => Reset();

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

            services.AddSingleton<ITenantConfigurationReader>(this);
            services.AddSingleton<IPlatformDependencyAvailability>(this);
            services.AddSingleton<ITenantIdentityConfigurationReader>(this);
            services.AddSingleton<IEntitlementReader>(this);
            services.AddSingleton<IAuditSink>(this);
            services.AddSingleton<ITenantRateLimiter>(this);
        });
    }

    public bool FederatedIdentityProviderAvailable { get; private set; } = true;

    public bool IsAvailable { get; private set; } = true;

    public void Reset()
    {
        FederatedIdentityProviderAvailable = true;
        IsAvailable = true;
        tenants.Clear();
        identityConfigurations.Clear();
        entitlements.Clear();

        tenants["company-123"] = new("company-123", "Contoso", TenantStatus.Active, "SaaSManaged", ["https://claude.ai"]);
        tenants["company-suspended"] = new("company-suspended", "Suspended Co", TenantStatus.Suspended, "SaaSManaged", ["https://claude.ai"]);
        tenants["company-deleted"] = new("company-deleted", "Deleted Co", TenantStatus.Deleted, "SaaSManaged", ["https://claude.ai"]);
        tenants["company-federated"] = new("company-federated", "Fabrikam", TenantStatus.Active, "Federated", ["https://claude.ai"]);
        tenants["company-misconfigured-federated"] = new("company-misconfigured-federated", "Northwind", TenantStatus.Active, "Federated", ["https://claude.ai"]);

        identityConfigurations["company-123"] = new(
            "company-123",
            TenantIdentityMode.SaaSManaged,
            null,
            TrustStatus.Ready,
            Issuer,
            DateTimeOffset.UtcNow);
        identityConfigurations["company-suspended"] = new(
            "company-suspended",
            TenantIdentityMode.SaaSManaged,
            null,
            TrustStatus.Ready,
            Issuer,
            DateTimeOffset.UtcNow);
        identityConfigurations["company-deleted"] = new(
            "company-deleted",
            TenantIdentityMode.SaaSManaged,
            null,
            TrustStatus.Ready,
            Issuer,
            DateTimeOffset.UtcNow);
        identityConfigurations["company-federated"] = new(
            "company-federated",
            TenantIdentityMode.Federated,
            "entra-fabrikam",
            TrustStatus.Ready,
            Issuer,
            DateTimeOffset.UtcNow);
        identityConfigurations["company-misconfigured-federated"] = new(
            "company-misconfigured-federated",
            TenantIdentityMode.Federated,
            "entra-northwind",
            TrustStatus.Misconfigured,
            Issuer,
            DateTimeOffset.UtcNow);

        entitlements["company-123"] =
        [
            new CapabilityDescriptor("tenant.echo", "Echoes a tenant-safe message.", ["capabilities.read"], true, 2),
            new CapabilityDescriptor("tenant.health", "Returns tenant-safe session health information.", ["capabilities.read"], true, 2)
        ];
        entitlements["company-federated"] =
        [
            new CapabilityDescriptor("tenant.echo", "Echoes a tenant-safe message.", ["capabilities.read"], true, 2),
            new CapabilityDescriptor("tenant.health", "Returns tenant-safe session health information.", ["capabilities.read"], true, 2)
        ];
        entitlements["company-suspended"] = [];
        entitlements["company-deleted"] = [];
        entitlements["company-misconfigured-federated"] =
        [
            new CapabilityDescriptor("tenant.echo", "Echoes a tenant-safe message.", ["capabilities.read"], true, 2)
        ];
    }

    public void SetFederatedIdentityProviderAvailability(bool available) => FederatedIdentityProviderAvailable = available;

    public void SetPlatformDependenciesAvailable(bool available) => IsAvailable = available;

    public Task<TenantRecord?> GetTenantAsync(string companyId, CancellationToken cancellationToken)
    {
        return Task.FromResult(tenants.TryGetValue(companyId, out TenantRecord? tenant) ? tenant : null);
    }

    public Task<TenantIdentityConfiguration?> GetConfigurationAsync(string companyId, CancellationToken cancellationToken)
        => Task.FromResult(identityConfigurations.TryGetValue(companyId, out TenantIdentityConfiguration? configuration) ? configuration : null);

    public Task<IReadOnlyCollection<CapabilityDescriptor>> GetCapabilitiesAsync(string companyId, CancellationToken cancellationToken)
        => Task.FromResult(entitlements.TryGetValue(companyId, out IReadOnlyCollection<CapabilityDescriptor>? capabilities) ? capabilities : Array.Empty<CapabilityDescriptor>());

    public Task WriteAsync(AuditRecord auditRecord, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<RateLimitLease> AcquireAsync(TenantContext tenantContext, string capabilityName, int concurrencyLimit, CancellationToken cancellationToken)
        => Task.FromResult(RateLimitLease.Granted(new NoopAsyncDisposable()));

    public bool TryCreateToken(string companyId, string userId, string authSource, out string? token, IEnumerable<string>? scopes = null)
    {
        if (string.Equals(authSource, TenantIdentityMode.Federated.ToString(), StringComparison.OrdinalIgnoreCase)
            && !FederatedIdentityProviderAvailable)
        {
            token = null;
            return false;
        }

        token = CreateToken(companyId, userId, authSource, scopes);
        return true;
    }

    public static string CreateToken(string companyId, string userId, IEnumerable<string>? scopes = null)
        => CreateToken(companyId, userId, TenantIdentityMode.SaaSManaged.ToString(), scopes);

    public static string CreateToken(string companyId, string userId, string authSource, IEnumerable<string>? scopes = null)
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
                new Claim("scope", string.Join(' ', scopes ?? ["capabilities.read"]))
            ],
            notBefore: DateTime.UtcNow.AddMinutes(-1),
            expires: DateTime.UtcNow.AddMinutes(15),
            signingCredentials: signingCredentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private sealed class NoopAsyncDisposable : IAsyncDisposable
    {
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
