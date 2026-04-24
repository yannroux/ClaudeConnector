using FluentAssertions;
using ClaudeConnector.McpGateway.Application.Abstractions.Platform;
using ClaudeConnector.McpGateway.Application.Capabilities.DiscoverCapabilities;
using ClaudeConnector.McpGateway.Domain.Capabilities;
using ClaudeConnector.McpGateway.Domain.Identity;
using ClaudeConnector.McpGateway.Domain.Sessions;
using ClaudeConnector.McpGateway.Domain.Tenancy;

namespace ClaudeConnector.McpGateway.Application.UnitTests.Capabilities;

public sealed class DiscoverCapabilitiesHandlerTests
{
    [Fact]
    public async Task HandleAsync_ShouldFilterDisabledAndUnauthorizedCapabilities()
    {
        DiscoverCapabilitiesHandler handler = new(new StubEntitlementReader(
        [
            new CapabilityDescriptor("tenant.echo", "Echo", ["capabilities.read"], true, 2),
            new CapabilityDescriptor("tenant.admin", "Admin", ["admin"], true, 1),
            new CapabilityDescriptor("tenant.disabled", "Disabled", ["capabilities.read"], false, 1)
        ]));

        McpSession session = new(
            "session-1",
            new TenantContext("company-123", "user-123", [], ["capabilities.read"], "SaaSManaged", "corr-1"),
            new UserIdentity("user-123", "company-123", "subject", [], ["capabilities.read"], "SaaSManaged", "jti-1"),
            null,
            "streamable-http",
            SessionState.Active,
            DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow,
            "corr-1");

        var result = await handler.HandleAsync(new DiscoverCapabilitiesQuery(session), CancellationToken.None);

        result.Succeeded.Should().BeTrue();
        result.Value!.Capabilities.Select(static capability => capability.Name).Should().Equal("tenant.echo");
    }

    private sealed class StubEntitlementReader(IReadOnlyCollection<CapabilityDescriptor> capabilities) : IEntitlementReader
    {
        public Task<IReadOnlyCollection<CapabilityDescriptor>> GetCapabilitiesAsync(string companyId, CancellationToken cancellationToken) =>
            Task.FromResult(capabilities);
    }
}
