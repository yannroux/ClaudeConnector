using System.Threading;
using ClaudeConnector.McpGateway.Application.Abstractions.Operations;

namespace ClaudeConnector.McpGateway.Host.Runtime;

public sealed class GracefulShutdownService(IHostApplicationLifetime applicationLifetime) : IHostedService, IRuntimeStateProvider
{
    private int startupComplete;
    private int draining;

    public bool StartupComplete => Volatile.Read(ref startupComplete) == 1;

    public bool IsDraining => Volatile.Read(ref draining) == 1;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        applicationLifetime.ApplicationStopping.Register(BeginShutdown);
        Interlocked.Exchange(ref startupComplete, 1);
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        BeginShutdown();
        return Task.CompletedTask;
    }

    public void BeginShutdown() => Interlocked.Exchange(ref draining, 1);
}
