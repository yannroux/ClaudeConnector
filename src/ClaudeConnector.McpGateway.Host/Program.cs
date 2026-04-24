using ClaudeConnector.McpGateway.Application.Capabilities.DiscoverCapabilities;
using ClaudeConnector.McpGateway.Application.Capabilities.InvokeCapability;
using ClaudeConnector.McpGateway.Application.Abstractions.Operations;
using ClaudeConnector.McpGateway.Application.Identity.EvaluateTenantIdentityConfiguration;
using ClaudeConnector.McpGateway.Application.Operations;
using ClaudeConnector.McpGateway.Application.Sessions.EstablishSession;
using ClaudeConnector.McpGateway.Host.Configuration;
using ClaudeConnector.McpGateway.Host.Endpoints;
using ClaudeConnector.McpGateway.Host.Mcp.Protocol;
using ClaudeConnector.McpGateway.Host.Mcp.ToolTypes;
using ClaudeConnector.McpGateway.Host.Observability;
using ClaudeConnector.McpGateway.Host.Runtime;
using ClaudeConnector.McpGateway.Infrastructure.DependencyInjection;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 1024 * 1024; // 1 MB max request body
});

builder.Services.AddProblemDetails();
builder.Services.AddHttpContextAccessor();
builder.Services.AddOptions<AuthenticationOptions>().BindConfiguration(AuthenticationOptions.SectionName);
builder.Services.AddOptions<PlatformDependencyOptions>().BindConfiguration(PlatformDependencyOptions.SectionName);
builder.Services.AddOptions<GatewayOptions>().BindConfiguration(GatewayOptions.SectionName);
builder.Services.AddGatewayInfrastructure(builder.Configuration);
builder.Services.AddSingleton<EstablishSessionHandler>();
builder.Services.AddSingleton<EvaluateTenantIdentityConfigurationHandler>();
builder.Services.AddSingleton<DiscoverCapabilitiesHandler>();
builder.Services.AddSingleton<InvokeCapabilityHandler>();
builder.Services.AddSingleton<DependencyReadinessEvaluator>();
builder.Services.AddSingleton<HealthSnapshotService>();
builder.Services.AddSingleton<GracefulShutdownService>();
builder.Services.AddSingleton<IRuntimeStateProvider>(static provider => provider.GetRequiredService<GracefulShutdownService>());
builder.Services.AddHostedService(static provider => provider.GetRequiredService<GracefulShutdownService>());
builder.Services.AddMcpServer()
    .WithHttpTransport(options =>
    {
        options.Stateless = true;
    })
    .WithToolsFromAssembly(typeof(TenantGatewayToolType).Assembly)
    .WithRequestFilters(filters =>
    {
        filters.AddListToolsFilter(next => async (request, cancellationToken) =>
        {
            ListToolsResult result = await next(request, cancellationToken);
            return await McpGatewayProtocolHandlers.FilterListToolsAsync(request, result, cancellationToken);
        });
    });
builder.Services.Configure<McpServerOptions>(options =>
{
    options.ServerInfo = new Implementation
    {
        Name = "claud4data-mcp-gateway",
        Version = "0.1.0"
    };
    options.ServerInstructions = "Use only tenant-authorized tools for the current authenticated user.";
});

WebApplication app = builder.Build();

app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<CorrelationMiddleware>();
app.UseMiddleware<McpGatewaySessionMiddleware>();
app.UseExceptionHandler();

app.MapGet("/", static () => Results.Ok(new { service = "claud4data-mcp-gateway", status = "ok" }));
app.MapHealthEndpoints();
app.MapMcp("/mcp");

app.Run();
