using System.Security.Claims;
using FluentAssertions;
using ClaudeConnector.McpGateway.Application.Abstractions.Auditing;
using ClaudeConnector.McpGateway.Application.Abstractions.Platform;
using ClaudeConnector.McpGateway.Application.Abstractions.Security;
using ClaudeConnector.McpGateway.Application.Identity.EvaluateTenantIdentityConfiguration;
using ClaudeConnector.McpGateway.Application.Sessions.EstablishSession;
using ClaudeConnector.McpGateway.Domain.Errors;
using ClaudeConnector.McpGateway.Domain.Identity;
using ClaudeConnector.McpGateway.Domain.Security;
using ClaudeConnector.McpGateway.Domain.Tenancy;

namespace ClaudeConnector.McpGateway.Application.UnitTests.Sessions;

public sealed class EstablishSessionHandlerTests
{
    [Fact]
    public async Task HandleAsync_ShouldEstablishSession_ForActiveTenant()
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
                new Claim("scope", "capabilities.read")
            ],
            DateTimeOffset.UtcNow,
            out CanonicalAccessToken? token,
            out _);

        EstablishSessionHandler handler = new(
            new StubTokenValidator(TokenValidationResult.Success(token!)),
            new StubTenantReader(new TenantRecord("company-123", "Contoso", TenantStatus.Active, "SaaSManaged", ["https://claude.ai"])),
            CreateIdentityEvaluationHandler(new TenantIdentityConfiguration("company-123", TenantIdentityMode.SaaSManaged, null, TrustStatus.Ready, "issuer", DateTimeOffset.UtcNow)),
            new StubAuditSink(),
            TimeProvider.System);

        var result = await handler.HandleAsync(new EstablishSessionRequest("Bearer token", "client-1", "https://claude.ai", "corr-1"), CancellationToken.None);

        result.Succeeded.Should().BeTrue();
        result.Value!.Session.TenantContext.CompanyId.Should().Be("company-123");
        result.Value.Session.State.Should().Be(Domain.Sessions.SessionState.Active);
    }

    [Fact]
    public async Task HandleAsync_ShouldDenySuspendedTenant()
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
                new Claim("exp", DateTimeOffset.UtcNow.AddMinutes(5).ToUnixTimeSeconds().ToString())
            ],
            DateTimeOffset.UtcNow,
            out CanonicalAccessToken? token,
            out _);

        EstablishSessionHandler handler = new(
            new StubTokenValidator(TokenValidationResult.Success(token!)),
            new StubTenantReader(new TenantRecord("company-123", "Contoso", TenantStatus.Suspended, "SaaSManaged", [])),
            CreateIdentityEvaluationHandler(new TenantIdentityConfiguration("company-123", TenantIdentityMode.SaaSManaged, null, TrustStatus.Ready, "issuer", DateTimeOffset.UtcNow)),
            new StubAuditSink(),
            TimeProvider.System);

        var result = await handler.HandleAsync(new EstablishSessionRequest("Bearer token", null, null, "corr-1"), CancellationToken.None);

        result.Succeeded.Should().BeFalse();
        result.ErrorCode.Should().Be(GatewayErrorCode.AuthorizationDenied);
    }

    private sealed class StubTokenValidator(TokenValidationResult result) : ICanonicalTokenValidator
    {
        public Task<TokenValidationResult> ValidateAsync(string bearerToken, CancellationToken cancellationToken) => Task.FromResult(result);
    }

    private sealed class StubTenantReader(TenantRecord tenantRecord) : ITenantConfigurationReader
    {
        public Task<TenantRecord?> GetTenantAsync(string companyId, CancellationToken cancellationToken) => Task.FromResult<TenantRecord?>(tenantRecord);
    }

    private sealed class StubTenantIdentityConfigurationReader(TenantIdentityConfiguration configuration) : ITenantIdentityConfigurationReader
    {
        public Task<TenantIdentityConfiguration?> GetConfigurationAsync(string companyId, CancellationToken cancellationToken) =>
            Task.FromResult<TenantIdentityConfiguration?>(configuration);
    }

    private sealed class StubAuditSink : IAuditSink
    {
        public Task WriteAsync(AuditRecord auditRecord, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private static EvaluateTenantIdentityConfigurationHandler CreateIdentityEvaluationHandler(TenantIdentityConfiguration configuration) =>
        new(new StubTenantIdentityConfigurationReader(configuration));
}
