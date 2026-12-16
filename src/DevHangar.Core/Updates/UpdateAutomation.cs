using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;

namespace DevHangar.Core.Updates;

/// <summary>
/// The scheduled part of updating: look for a new image now and then, and, only if the user turned it on, install it
/// inside the chosen window. By default it only looks, and the user decides.
/// </summary>
public sealed class UpdateAutomation(
    DevHangarOptions options,
    IUpdateService updates,
    ISettingsStore settings,
    IOperationStore operations,
    UpdateCache cache,
    TimeProvider timeProvider)
{
    public static readonly TimeSpan CheckInterval = TimeSpan.FromHours(6);

    public async Task TickAsync(CancellationToken cancellationToken)
    {
        var configured = await updates.GetSettingsAsync(cancellationToken);

        if (!configured.CheckEnabled)
        {
            return;
        }

        if (IsCheckDue())
        {
            await updates.CheckAsync(cancellationToken);
        }

        if (configured.AutoUpdateEnabled && options.SelfUpdateEnabled)
        {
            await InstallIfAllowedAsync(configured, cancellationToken);
        }
    }

    private bool IsCheckDue()
    {
        var last = cache.Last;

        return last is null || timeProvider.GetUtcNow() - last.CheckedAt >= CheckInterval;
    }

    private async Task InstallIfAllowedAsync(UpdateSettings configured, CancellationToken cancellationToken)
    {
        var check = cache.Last;

        if (check is not { UpdateAvailable: true, LatestDigest: not null })
        {
            return;
        }

        if (!configured.IsInWindow(timeProvider.GetLocalNow().Hour))
        {
            return;
        }

        var unfinished = await operations.ListUnfinishedAsync(cancellationToken);
        var alreadyTried = await settings.GetAsync(Setting.AutoUpdateAttemptedDigestKey, cancellationToken);

        if (unfinished.Count > 0 || alreadyTried == check.LatestDigest)
        {
            return;
        }

        // Recorded before starting: if the new version fails and is rolled back, it must not be retried in a loop.
        await settings.SetAsync(Setting.AutoUpdateAttemptedDigestKey, check.LatestDigest, cancellationToken);
        await updates.StartUpdateAsync(cancellationToken);
    }
}
