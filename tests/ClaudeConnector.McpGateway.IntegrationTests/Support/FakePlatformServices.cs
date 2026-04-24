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
using Microsoft.IdentityModel.Tokens;

namespace ClaudeConnector.McpGateway.IntegrationTests.Support;

public sealed class FakePlatformServices :
    ITenantConfigurationReader,
    IPlatformDependencyAvailability,
    ITenantIdentityConfigurationReader,
    IEntitlementReader,
    IAuditSink,
    ITenantRateLimiter
{
    private const string CanonicalIssuer = "https://auth.integration.local";
    private readonly Dictionary<string, TenantRecord> tenants = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, TenantIdentityConfiguration> identityConfigurations = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, IReadOnlyCollection<CapabilityDescriptor>> entitlements = new(StringComparer.OrdinalIgnoreCase);

    public FakePlatformServices() => Reset();

    public List<AuditRecord> AuditEvents { get; } = [];

    public bool FederatedIdentityProviderAvailable { get; private set; } = true;

    public bool IsAvailable { get; private set; } = true;

    public void Reset()
    {
        AuditEvents.Clear();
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
            CanonicalIssuer,
            DateTimeOffset.UtcNow);
        identityConfigurations["company-suspended"] = new(
            "company-suspended",
            TenantIdentityMode.SaaSManaged,
            null,
            TrustStatus.Ready,
            CanonicalIssuer,
            DateTimeOffset.UtcNow);
        identityConfigurations["company-deleted"] = new(
            "company-deleted",
            TenantIdentityMode.SaaSManaged,
            null,
            TrustStatus.Ready,
            CanonicalIssuer,
            DateTimeOffset.UtcNow);
        identityConfigurations["company-federated"] = new(
            "company-federated",
            TenantIdentityMode.Federated,
            "entra-fabrikam",
            TrustStatus.Ready,
            CanonicalIssuer,
            DateTimeOffset.UtcNow);
        identityConfigurations["company-misconfigured-federated"] = new(
            "company-misconfigured-federated",
            TenantIdentityMode.Federated,
            "entra-northwind",
            TrustStatus.Misconfigured,
            CanonicalIssuer,
            DateTimeOffset.UtcNow);

        entitlements["company-123"] =
        [
            new CapabilityDescriptor("tenant.echo", "Echoes a tenant-safe message.", ["capabilities.read"], true, 2),
            new CapabilityDescriptor("tenant.health", "Returns tenant-safe session health information.", ["capabilities.read"], true, 2)
        ];
        entitlements["company-suspended"] = [];
        entitlements["company-deleted"] = [];
        entitlements["company-federated"] =
        [
            new CapabilityDescriptor("tenant.echo", "Echoes a tenant-safe message.", ["capabilities.read"], true, 2),
            new CapabilityDescriptor("tenant.health", "Returns tenant-safe session health information.", ["capabilities.read"], true, 2)
        ];
        entitlements["company-misconfigured-federated"] =
        [
            new CapabilityDescriptor("tenant.echo", "Echoes a tenant-safe message.", ["capabilities.read"], true, 2)
        ];
    }

    public void SetFederatedIdentityProviderAvailability(bool available) => FederatedIdentityProviderAvailable = available;

    public void SetPlatformDependenciesAvailable(bool available) => IsAvailable = available;

    public Task<TenantRecord?> GetTenantAsync(string companyId, CancellationToken cancellationToken)
        => Task.FromResult(tenants.TryGetValue(companyId, out TenantRecord? tenant) ? tenant : null);

    public Task<TenantIdentityConfiguration?> GetConfigurationAsync(string companyId, CancellationToken cancellationToken)
        => Task.FromResult(identityConfigurations.TryGetValue(companyId, out TenantIdentityConfiguration? configuration) ? configuration : null);

    public Task<IReadOnlyCollection<CapabilityDescriptor>> GetCapabilitiesAsync(string companyId, CancellationToken cancellationToken)
        => Task.FromResult(entitlements.TryGetValue(companyId, out IReadOnlyCollection<CapabilityDescriptor>? capabilities) ? capabilities : Array.Empty<CapabilityDescriptor>());

    public Task WriteAsync(AuditRecord auditRecord, CancellationToken cancellationToken)
    {
        AuditEvents.Add(auditRecord);
        return Task.CompletedTask;
    }

    public Task<RateLimitLease> AcquireAsync(TenantContext tenantContext, string capabilityName, int concurrencyLimit, CancellationToken cancellationToken)
        => Task.FromResult(RateLimitLease.Granted(new NoopAsyncDisposable()));

    public bool TryCreateToken(
        string issuer,
        string audience,
        string signingKey,
        string companyId,
        string userId,
        string authSource,
        out string? token,
        IEnumerable<string>? scopes = null)
    {
        if (string.Equals(authSource, TenantIdentityMode.Federated.ToString(), StringComparison.OrdinalIgnoreCase)
            && !FederatedIdentityProviderAvailable)
        {
            token = null;
            return false;
        }

        token = CreateToken(issuer, audience, signingKey, companyId, userId, authSource, scopes);
        return true;
    }

    public static string CreateToken(
        string issuer,
        string audience,
        string signingKey,
        string companyId,
        string userId,
        IEnumerable<string>? scopes = null)
        => CreateToken(issuer, audience, signingKey, companyId, userId, TenantIdentityMode.SaaSManaged.ToString(), scopes);

    public static string CreateToken(
        string issuer,
        string audience,
        string signingKey,
        string companyId,
        string userId,
        string authSource,
        IEnumerable<string>? scopes = null)
    {
        SigningCredentials signingCredentials = new(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
            SecurityAlgorithms.HmacSha256);

        List<Claim> claims =
            [
                new("companyId", companyId),
                new("userId", userId),
                new("sub", userId),
                new("jti", Guid.NewGuid().ToString("N")),
                new("authSource", authSource),
                new("scope", string.Join(' ', scopes ?? ["capabilities.read"]))
            ];

        JwtSecurityToken token = new(
            issuer: issuer,
            audience: audience,
            claims: claims,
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
