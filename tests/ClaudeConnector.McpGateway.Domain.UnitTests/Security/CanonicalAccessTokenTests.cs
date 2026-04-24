using System.Security.Claims;
using FluentAssertions;
using ClaudeConnector.McpGateway.Domain.Errors;
using ClaudeConnector.McpGateway.Domain.Security;

namespace ClaudeConnector.McpGateway.Domain.UnitTests.Security;

public sealed class CanonicalAccessTokenTests
{
    [Fact]
    public void TryCreate_ShouldFailClosed_WhenCompanyIdIsMissing()
    {
        Claim[] claims =
        [
            new("userId", "user-123"),
            new("iss", "issuer"),
            new("aud", "audience"),
            new("sub", "subject"),
            new("jti", "jti-1"),
            new("iat", DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString()),
            new("exp", DateTimeOffset.UtcNow.AddMinutes(5).ToUnixTimeSeconds().ToString()),
            new("scope", "capabilities.read")
        ];

        bool success = CanonicalAccessToken.TryCreate(claims, DateTimeOffset.UtcNow, out CanonicalAccessToken? token, out GatewayErrorCode errorCode);

        success.Should().BeFalse();
        token.Should().BeNull();
        errorCode.Should().Be(GatewayErrorCode.TenantContextInvalid);
    }

    [Fact]
    public void TryCreate_ShouldFailClosed_WhenTokenIsExpired()
    {
        Claim[] claims =
        [
            new("companyId", "company-123"),
            new("userId", "user-123"),
            new("iss", "issuer"),
            new("aud", "audience"),
            new("sub", "subject"),
            new("jti", "jti-1"),
            new("iat", DateTimeOffset.UtcNow.AddMinutes(-10).ToUnixTimeSeconds().ToString()),
            new("exp", DateTimeOffset.UtcNow.AddMinutes(-1).ToUnixTimeSeconds().ToString())
        ];

        bool success = CanonicalAccessToken.TryCreate(claims, DateTimeOffset.UtcNow, out _, out GatewayErrorCode errorCode);

        success.Should().BeFalse();
        errorCode.Should().Be(GatewayErrorCode.AuthenticationFailed);
    }

    [Fact]
    public void TryCreate_ShouldPopulateCanonicalToken_WhenClaimsAreValid()
    {
        Claim[] claims =
        [
            new("companyId", "company-123"),
            new("userId", "user-123"),
            new("iss", "issuer"),
            new("aud", "audience"),
            new("sub", "subject"),
            new("jti", "jti-1"),
            new("iat", DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString()),
            new("exp", DateTimeOffset.UtcNow.AddMinutes(5).ToUnixTimeSeconds().ToString()),
            new("scope", "capabilities.read capabilities.invoke"),
            new(ClaimTypes.Role, "Reader"),
            new("authSource", "SaaSManaged")
        ];

        bool success = CanonicalAccessToken.TryCreate(claims, DateTimeOffset.UtcNow, out CanonicalAccessToken? token, out _);

        success.Should().BeTrue();
        token.Should().NotBeNull();
        token!.CompanyId.Should().Be("company-123");
        token.UserId.Should().Be("user-123");
        token.Scopes.Should().Contain(["capabilities.read", "capabilities.invoke"]);
        token.Roles.Should().Contain("Reader");
    }
}
