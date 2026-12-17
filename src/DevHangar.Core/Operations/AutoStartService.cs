using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DevHangar.Core.Operations;

/// <summary>
/// Runs <see cref="AutoStarter"/> once at startup. Docker may still be coming up after a reboot, so it retries a few times.
/// </summary>
public sealed class AutoStartService(IServiceScopeFactory scopeFactory, ILogger<AutoStartService> logger) : BackgroundService
{
    private const int Attempts = 6;

    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(10);

    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "Docker may not be ready yet. The failure is logged and retried.")]
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        for (var attempt = 1; attempt <= Attempts; attempt++)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var starter = scope.ServiceProvider.GetRequiredService<AutoStarter>();
                var started = await starter.StartAsync(stoppingToken);

                LogStarted(started);

                return;
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Auto-start attempt {Attempt} failed", attempt);
                await Task.Delay(RetryDelay, stoppingToken);
            }
        }

        logger.LogError("Auto-start gave up after {Attempts} attempts; workspaces marked for auto-start were not started", Attempts);
    }

    private void LogStarted(int started)
    {
        if (started == 0)
        {
            logger.LogDebug("Auto-start found no workspaces to start");

            return;
        }

        logger.LogInformation("Auto-start queued {Count} workspace(s)", started);
    }
}
