using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DevHangar.Core.Checks;

/// <summary>
/// Runs the self-checks once at startup and logs the outcome, so a broken setup is visible in `docker logs`.
/// </summary>
public sealed class StartupCheckService(IServiceScopeFactory scopeFactory, ILogger<StartupCheckService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var scope = scopeFactory.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<ISelfCheckService>();

        var checks = await service.RunAsync(stoppingToken);

        foreach (var check in checks)
        {
            var level = LevelFor(check.Status);
            logger.Log(level, "Self-check {Name}: {Status} - {Detail}", check.Name, check.Status, check.Detail);
        }
    }

    private static LogLevel LevelFor(CheckStatus status) => status switch
    {
        CheckStatus.Fail => LogLevel.Error,
        CheckStatus.Warn => LogLevel.Warning,
        _ => LogLevel.Information,
    };
}
