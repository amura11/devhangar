using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DevHangar.Core.Updates;

public sealed class UpdateCheckService(IServiceScopeFactory scopeFactory, ILogger<UpdateCheckService> logger) : BackgroundService
{
    private static readonly TimeSpan StartupDelay = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan TickInterval = TimeSpan.FromMinutes(10);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await SaveSnapshotAsync(stoppingToken);
            await Task.Delay(StartupDelay, stoppingToken);

            using var timer = new PeriodicTimer(TickInterval);

            do
            {
                await TickOnceAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // Shutting down.
        }
    }

    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "Not being able to save the snapshot must not stop DevHangar from starting.")]
    private async Task SaveSnapshotAsync(CancellationToken stoppingToken)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var host = scope.ServiceProvider.GetRequiredService<ISelfUpdateHost>();
            var options = scope.ServiceProvider.GetRequiredService<DevHangarOptions>();

            await host.SaveImageSnapshotAsync(Path.Combine(options.DataDir, "updates"), stoppingToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Could not save a snapshot of the running image's configuration");
        }
    }

    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "A failed check must not stop the schedule.")]
    private async Task TickOnceAsync(CancellationToken stoppingToken)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var automation = scope.ServiceProvider.GetRequiredService<UpdateAutomation>();

            await automation.TickAsync(stoppingToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Update check failed");
        }
    }
}
