using System.Diagnostics.CodeAnalysis;
using DevHangar.Core.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DevHangar.Core.Backup;

/// <summary>
/// Pushes the Config Store on the interval chosen in Settings. An interval of zero means push by hand only.
/// </summary>
public sealed class ConfigBackupScheduler(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<ConfigBackupScheduler> logger) : BackgroundService
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(10);

    private DateTimeOffset _lastPush;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _lastPush = timeProvider.GetUtcNow();
        using var timer = new PeriodicTimer(CheckInterval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await PushIfDueAsync(stoppingToken);
        }
    }

    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "A failed backup is logged and retried on the next interval.")]
    private async Task PushIfDueAsync(CancellationToken stoppingToken)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var settings = await scope.ServiceProvider.GetRequiredService<ISettingsService>().GetAsync(stoppingToken);

            var interval = TimeSpan.FromHours(settings.ConfigStorePushIntervalHours);
            var due = settings.ConfigStorePushIntervalHours > 0
                && !string.IsNullOrEmpty(settings.ConfigStoreRemoteUrl)
                && timeProvider.GetUtcNow() - _lastPush >= interval;

            if (!due)
            {
                return;
            }

            await scope.ServiceProvider.GetRequiredService<IConfigBackupService>().PushAsync(stoppingToken);
            _lastPush = timeProvider.GetUtcNow();
        }
        catch (OperationCanceledException)
        {
            // Shutting down.
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Scheduled Config Store push failed");
        }
    }
}
