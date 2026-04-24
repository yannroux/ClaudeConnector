using FluentAssertions;
using ClaudeConnector.McpGateway.Application.Abstractions.Platform;
using ClaudeConnector.McpGateway.Application.Identity.EvaluateTenantIdentityConfiguration;
using ClaudeConnector.McpGateway.Domain.Errors;
using ClaudeConnector.McpGateway.Domain.Identity;

namespace ClaudeConnector.McpGateway.Application.UnitTests.Identity;

public sealed class EvaluateTenantIdentityConfigurationHandlerTests
{
    [Fact]
    public async Task HandleAsync_ShouldAllowCanonicalParityAcrossAuthModes()
    {
        EvaluateTenantIdentityConfigurationHandler handler = new(
            new StubTenantIdentityConfigurationReader(
                new TenantIdentityConfiguration(
                    "company-federated",
                    TenantIdentityMode.Federated,
                    "entra-fabrikam",
                    TrustStatus.Ready,
                    "issuer",
                    DateTimeOffset.UtcNow)));

        var result = await handler.HandleAsync("company-federated", "Federated", "issuer", CancellationToken.None);

        result.Succeeded.Should().BeTrue();
        result.Value!.Configuration.Mode.Should().Be(TenantIdentityMode.Federated);
        result.Value.AuthSource.Should().Be("Federated");
    }

    [Fact]
    public async Task HandleAsync_ShouldDenyWhenTrustStatusIsNotReady()
    {
        EvaluateTenantIdentityConfigurationHandler handler = new(
            new StubTenantIdentityConfigurationReader(
                new TenantIdentityConfiguration(
                    "company-federated",
                    TenantIdentityMode.Federated,
                    "entra-fabrikam",
                    TrustStatus.Misconfigured,
                    "issuer",
                    DateTimeOffset.UtcNow)));

        var result = await handler.HandleAsync("company-federated", "Federated", "issuer", CancellationToken.None);

        result.Succeeded.Should().BeFalse();
        result.ErrorCode.Should().Be(GatewayErrorCode.AuthorizationDenied);
    }

    [Fact]
    public async Task HandleAsync_ShouldFailClosedWhenAuthSourceDoesNotMatch()
    {
        EvaluateTenantIdentityConfigurationHandler handler = new(
            new StubTenantIdentityConfigurationReader(
                new TenantIdentityConfiguration(
                    "company-123",
                    TenantIdentityMode.SaaSManaged,
                    null,
                    TrustStatus.Ready,
                    "issuer",
                    DateTimeOffset.UtcNow)));

        var result = await handler.HandleAsync("company-123", "Federated", "issuer", CancellationToken.None);

        result.Succeeded.Should().BeFalse();
        result.ErrorCode.Should().Be(GatewayErrorCode.TenantContextInvalid);
    }

    private sealed class StubTenantIdentityConfigurationReader(TenantIdentityConfiguration configuration) : ITenantIdentityConfigurationReader
    {
        public Task<TenantIdentityConfiguration?> GetConfigurationAsync(string companyId, CancellationToken cancellationToken) =>
            Task.FromResult<TenantIdentityConfiguration?>(configuration);
    }
}
