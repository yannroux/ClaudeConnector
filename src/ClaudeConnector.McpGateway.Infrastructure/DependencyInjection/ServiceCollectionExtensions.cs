using Azure.Identity;
using ClaudeConnector.McpGateway.Application.Abstractions.Auditing;
using ClaudeConnector.McpGateway.Application.Abstractions.Operations;
using ClaudeConnector.McpGateway.Application.Abstractions.Platform;
using ClaudeConnector.McpGateway.Application.Abstractions.Security;
using ClaudeConnector.McpGateway.Application.Abstractions.Throttling;
using ClaudeConnector.McpGateway.Infrastructure.Authentication;
using ClaudeConnector.McpGateway.Infrastructure.Auditing;
using ClaudeConnector.McpGateway.Infrastructure.Caching;
using ClaudeConnector.McpGateway.Infrastructure.Health;
using ClaudeConnector.McpGateway.Infrastructure.Platform;
using ClaudeConnector.McpGateway.Infrastructure.Resilience;
using ClaudeConnector.McpGateway.Infrastructure.Telemetry;
using ClaudeConnector.McpGateway.Infrastructure.Throttling;
using Microsoft.Extensions.Azure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ClaudeConnector.McpGateway.Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddGatewayInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        string? keyVaultUri = configuration["Azure:KeyVaultUri"];
        services.AddAzureClients(builder =>
        {
            builder.UseCredential(new DefaultAzureCredential());
            if (Uri.TryCreate(keyVaultUri, UriKind.Absolute, out Uri? parsedKeyVaultUri))
            {
                builder.AddSecretClient(parsedKeyVaultUri);
            }
        });

        if (configuration.GetValue<bool>("Gateway:EnableDistributedThrottling")
            && !string.IsNullOrWhiteSpace(configuration["Redis:ConnectionString"]))
        {
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = configuration["Redis:ConnectionString"];
            });
        }

        services.AddHttpClient<TenantConfigurationClient>()
            .AddPolicyHandler(HttpPolicyRegistry.CreateStandardPolicy());
        services.AddHttpClient<EntitlementsClient>()
            .AddPolicyHandler(HttpPolicyRegistry.CreateStandardPolicy());
        services.AddHttpClient<TenantIdentityConfigurationClient>()
            .AddPolicyHandler(HttpPolicyRegistry.CreateStandardPolicy());

        services.AddGatewayTelemetry(configuration);

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<TenantIdentityConfigurationCache>();
        services.AddSingleton<AuditEventFactory>();
        services.AddSingleton<IDependencyReadinessProbe, TokenMetadataHealthCheck>();
        services.AddSingleton<IDependencyReadinessProbe, PlatformDependencyHealthCheck>();
        services.AddSingleton<ICanonicalTokenValidator, JwtCanonicalTokenValidator>();
        services.AddSingleton<ITenantConfigurationReader>(static provider => provider.GetRequiredService<TenantConfigurationClient>());
        services.AddSingleton<IEntitlementReader>(static provider => provider.GetRequiredService<EntitlementsClient>());
        services.AddSingleton<ITenantIdentityConfigurationReader>(static provider => provider.GetRequiredService<TenantIdentityConfigurationClient>());
        services.AddSingleton<IAuditSink, OpenTelemetryAuditSink>();
        services.AddSingleton<ITenantRateLimiter, InMemoryTenantRateLimiter>();

        return services;
    }
}
