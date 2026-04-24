using ClaudeConnector.McpGateway.Application.Abstractions.Auditing;
using ClaudeConnector.McpGateway.Application.Abstractions.Operations;
using ClaudeConnector.McpGateway.Application.Abstractions.Platform;
using ClaudeConnector.McpGateway.Application.Abstractions.Throttling;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ClaudeConnector.McpGateway.IntegrationTests.Support;

public sealed class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    public const string Issuer = "https://auth.integration.local";
    public const string Audience = "claud4data-mcp-gateway";
    public const string SigningKey = "integration-test-signing-key-123456789";

    public FakePlatformServices PlatformServices { get; } = new();

    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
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
            services.RemoveAll<ITenantIdentityConfigurationReader>();
            services.RemoveAll<IEntitlementReader>();
            services.RemoveAll<IAuditSink>();
            services.RemoveAll<ITenantRateLimiter>();

            services.AddSingleton(PlatformServices);
            services.AddSingleton<IPlatformDependencyAvailability>(static provider => provider.GetRequiredService<FakePlatformServices>());
            services.AddSingleton<ITenantConfigurationReader>(static provider => provider.GetRequiredService<FakePlatformServices>());
            services.AddSingleton<ITenantIdentityConfigurationReader>(static provider => provider.GetRequiredService<FakePlatformServices>());
            services.AddSingleton<IEntitlementReader>(static provider => provider.GetRequiredService<FakePlatformServices>());
            services.AddSingleton<IAuditSink>(static provider => provider.GetRequiredService<FakePlatformServices>());
            services.AddSingleton<ITenantRateLimiter>(static provider => provider.GetRequiredService<FakePlatformServices>());
        });
    }
}
