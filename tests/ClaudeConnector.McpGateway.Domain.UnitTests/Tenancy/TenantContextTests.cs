using System.Security.Claims;
using FluentAssertions;
using ClaudeConnector.McpGateway.Domain.Security;
using ClaudeConnector.McpGateway.Domain.Tenancy;

namespace ClaudeConnector.McpGateway.Domain.UnitTests.Tenancy;

public sealed class TenantContextTests
{
    [Fact]
    public void Create_ShouldDeriveTenantContextFromToken()
    {
        CanonicalAccessToken.TryCreate(
            [
                new Claim("companyId", "company-123"),
                new Claim("userId", "user-123"),
                new Claim("iss", "issuer"),
                new Claim("aud", "audience"),
                new Claim("sub", "subject"),
                new Claim("jti", "jti-1"),
                new Claim("iat", DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString()),
                new Claim("exp", DateTimeOffset.UtcNow.AddMinutes(5).ToUnixTimeSeconds().ToString()),
                new Claim("scope", "capabilities.read"),
                new Claim("authSource", "Federated")
            ],
            DateTimeOffset.UtcNow,
            out CanonicalAccessToken? token,
            out _);

        TenantContext tenantContext = TenantContext.Create(token!, "corr-1");

        tenantContext.CompanyId.Should().Be("company-123");
        tenantContext.UserId.Should().Be("user-123");
        tenantContext.AuthSource.Should().Be("Federated");
    }

    [Fact]
    public void HasRequiredScopes_ShouldRequireAllRequestedScopes()
    {
        TenantContext tenantContext = new(
            "company-123",
            "user-123",
            [],
            ["capabilities.read", "capabilities.invoke"],
            "SaaSManaged",
            "corr-1");

        tenantContext.HasRequiredScopes(["capabilities.read"]).Should().BeTrue();
        tenantContext.HasRequiredScopes(["capabilities.read", "admin"]).Should().BeFalse();
    }
}
