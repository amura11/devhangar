using DevHangar.Core.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DevHangar.Core.Operations;

/// <summary>
/// Listens to Docker events for DevHangar's containers and reconciles the affected workspace.
/// Reconnects with a pause when the daemon connection drops.
/// </summary>
public sealed class ReconcilerService(
    IServiceScopeFactory scopeFactory,
    IContainerEngine containers,
    ILogger<ReconcilerService> logger) : BackgroundService
{
    private static readonly TimeSpan ReconnectDelay = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await WatchOnceAsync(stoppingToken);

            await Task.Delay(ReconnectDelay, stoppingToken);
        }
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Design",
        "CA1031:Do not catch general exception types",
        Justification = "A failure in the watcher must not stop the host. It is logged and the watcher reconnects.")]
    private async Task WatchOnceAsync(CancellationToken stoppingToken)
    {
        try
        {
            await ReconcileAllAsync(stoppingToken);

            await foreach (var containerEvent in containers.WatchAsync(stoppingToken))
            {
                await ReconcileOneAsync(containerEvent.WorkspaceId, stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            // Shutting down.
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Docker event watcher failed, will retry");
        }
    }

    private async Task ReconcileAllAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var reconciler = scope.ServiceProvider.GetRequiredService<WorkspaceStatusReconciler>();

        await reconciler.ReconcileAllAsync(cancellationToken);
    }

    private async Task ReconcileOneAsync(Guid workspaceId, CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var reconciler = scope.ServiceProvider.GetRequiredService<WorkspaceStatusReconciler>();

        await reconciler.ReconcileAsync(workspaceId, cancellationToken);
    }
}
