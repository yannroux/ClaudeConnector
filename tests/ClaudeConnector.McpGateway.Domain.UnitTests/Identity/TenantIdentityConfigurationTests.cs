using FluentAssertions;
using ClaudeConnector.McpGateway.Domain.Identity;

namespace ClaudeConnector.McpGateway.Domain.UnitTests.Identity;

public sealed class TenantIdentityConfigurationTests
{
    [Fact]
    public void MatchesAuthSource_ShouldRequireConfiguredIdentityMode()
    {
        TenantIdentityConfiguration configuration = new(
            "company-federated",
            TenantIdentityMode.Federated,
            "entra-fabrikam",
            TrustStatus.Ready,
            "issuer",
            DateTimeOffset.UtcNow);

        configuration.MatchesAuthSource("Federated").Should().BeTrue();
        configuration.MatchesAuthSource("SaaSManaged").Should().BeFalse();
    }

    [Fact]
    public void TrustIsReady_ShouldOnlyBeTrueForReadyConfigurations()
    {
        TenantIdentityConfiguration ready = new("company-123", TenantIdentityMode.SaaSManaged, null, TrustStatus.Ready, "issuer", DateTimeOffset.UtcNow);
        TenantIdentityConfiguration misconfigured = ready with { TrustStatus = TrustStatus.Misconfigured };
        TenantIdentityConfiguration disabled = ready with { TrustStatus = TrustStatus.Disabled };

        ready.TrustIsReady.Should().BeTrue();
        misconfigured.TrustIsReady.Should().BeFalse();
        disabled.TrustIsReady.Should().BeFalse();
    }
}
