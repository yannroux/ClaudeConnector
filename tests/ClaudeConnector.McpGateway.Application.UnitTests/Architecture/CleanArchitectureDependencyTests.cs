using FluentAssertions;
using ClaudeConnector.McpGateway.Application.Sessions.EstablishSession;
using ClaudeConnector.McpGateway.Domain.Security;

namespace ClaudeConnector.McpGateway.Application.UnitTests.Architecture;

public sealed class CleanArchitectureDependencyTests
{
    [Fact]
    public void ApplicationAssembly_ShouldNotReferenceHostOrInfrastructure()
    {
        string[] references = typeof(EstablishSessionHandler)
            .Assembly
            .GetReferencedAssemblies()
            .Select(static assembly => assembly.Name!)
            .ToArray();

        references.Should().NotContain("ClaudeConnector.McpGateway.Host");
        references.Should().NotContain("ClaudeConnector.McpGateway.Infrastructure");
    }

    [Fact]
    public void DomainAssembly_ShouldNotReferenceOuterLayers()
    {
        string[] references = typeof(CanonicalAccessToken)
            .Assembly
            .GetReferencedAssemblies()
            .Select(static assembly => assembly.Name!)
            .ToArray();

        references.Should().NotContain("ClaudeConnector.McpGateway.Application");
        references.Should().NotContain("ClaudeConnector.McpGateway.Host");
        references.Should().NotContain("ClaudeConnector.McpGateway.Infrastructure");
    }
}
