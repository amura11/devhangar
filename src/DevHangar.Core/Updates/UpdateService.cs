using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;

namespace DevHangar.Core.Updates;

public sealed class UpdateService(
    DevHangarOptions options,
    ISelfUpdateHost host,
    IRegistryClient registry,
    ISettingsStore settings,
    IOperationStore operations,
    IDatabaseBackup backup,
    UpdateCache cache,
    TimeProvider timeProvider) : IUpdateService
{
    public const string UpdaterSuffix = "-updater";

    private const int BackupsToKeep = 5;
    private const string ResultFileName = "last-update.json";

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public async Task<UpdateStatus> GetStatusAsync(CancellationToken cancellationToken)
    {
        var self = await host.FindSelfAsync(cancellationToken);
        var reason = DescribeWhyNot(self) ?? DescribeIfDisabled();
        var inProgress = await host.IsUpdaterRunningAsync(cancellationToken);
        var lastUpdate = await ReadLastOutcomeAsync(cancellationToken);

        return new UpdateStatus(options.Version, self?.Image?.ToString(), reason is null, reason, inProgress, cache.Last, lastUpdate);
    }

    public async Task<UpdateStatus> CheckAsync(CancellationToken cancellationToken)
    {
        cache.Last = await CheckRegistryAsync(cancellationToken);

        return await GetStatusAsync(cancellationToken);
    }

    public async Task StartUpdateAsync(CancellationToken cancellationToken)
    {
        var self = await host.FindSelfAsync(cancellationToken);
        var reason = DescribeIfDisabled() ?? DescribeWhyNot(self);

        if (reason is not null || self?.Image is null)
        {
            throw DevHangarException.Conflict(reason ?? "DevHangar cannot update itself here.");
        }

        await EnsureNothingIsRunningAsync(cancellationToken);

        await BackUpDatabaseAsync(cancellationToken);

        var updaterImage = ResolveUpdaterImage(self.Image);
        await host.PullAsync(updaterImage, cancellationToken);

        var resultFile = ResultFilePath();
        Directory.CreateDirectory(Path.GetDirectoryName(resultFile)!);
        var launch = new UpdaterLaunch(updaterImage.ToString(), self.Id, self.DockerSocketSource, options.DataDir, resultFile, Path.GetDirectoryName(resultFile)!, self.Image.ToString());

        await host.StartUpdaterAsync(launch, cancellationToken);
    }

    public async Task<UpdateSettings> GetSettingsAsync(CancellationToken cancellationToken)
    {
        var defaults = UpdateSettings.Default;

        var check = await settings.GetAsync(Setting.UpdateCheckEnabledKey, cancellationToken);
        var auto = await settings.GetAsync(Setting.AutoUpdateEnabledKey, cancellationToken);
        var start = await settings.GetAsync(Setting.AutoUpdateWindowStartKey, cancellationToken);
        var end = await settings.GetAsync(Setting.AutoUpdateWindowEndKey, cancellationToken);

        return new UpdateSettings(
            check is null ? defaults.CheckEnabled : check == "true",
            auto == "true",
            ParseHour(start, defaults.WindowStartHour),
            ParseHour(end, defaults.WindowEndHour));
    }

    public async Task<UpdateSettings> SaveSettingsAsync(UpdateSettings desired, CancellationToken cancellationToken)
    {
        if (!IsHour(desired.WindowStartHour) || !IsHour(desired.WindowEndHour))
        {
            throw DevHangarException.Invalid("The update window hours must be between 0 and 23.");
        }

        await settings.SetAsync(Setting.UpdateCheckEnabledKey, desired.CheckEnabled ? "true" : "false", cancellationToken);
        await settings.SetAsync(Setting.AutoUpdateEnabledKey, desired.AutoUpdateEnabled ? "true" : "false", cancellationToken);
        await settings.SetAsync(Setting.AutoUpdateWindowStartKey, desired.WindowStartHour.ToString(CultureInfo.InvariantCulture), cancellationToken);
        await settings.SetAsync(Setting.AutoUpdateWindowEndKey, desired.WindowEndHour.ToString(CultureInfo.InvariantCulture), cancellationToken);

        return desired;
    }

    private string? DescribeIfDisabled()
    {
        if (options.SelfUpdateEnabled)
        {
            return null;
        }

        return "Self-update is turned off. Update DevHangar through the tool that runs it (Unraid, Portainer, Watchtower or "
            + "docker compose), or set DEVHANGAR_SELF_UPDATE=true to let DevHangar update itself.";
    }

    private static string? DescribeWhyNot(SelfContainer? self)
    {
        if (self is null)
        {
            return "DevHangar is not running in a Docker container (or cannot see its own container), so it cannot replace itself.";
        }

        if (self.Image is null)
        {
            return "The container was started from an image pinned by digest, so there is no tag to follow.";
        }

        return null;
    }

    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "A registry that is down or slow is reported as the check's error, not thrown.")]
    private async Task<UpdateCheck> CheckRegistryAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var self = await host.FindSelfAsync(cancellationToken);
        var reason = DescribeWhyNot(self);

        if (reason is not null || self?.Image is null)
        {
            return new UpdateCheck(now, null, null, reason);
        }

        try
        {
            var latest = await registry.GetDigestAsync(self.Image, cancellationToken);

            return Compare(now, self, latest);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            if (self.NewerImagePulled)
            {
                // The new image is already on this machine, so the registry is not needed to know there is an update.
                return new UpdateCheck(now, true, null, null);
            }

            return new UpdateCheck(now, null, null, $"Could not reach the registry: {exception.Message}");
        }
    }

    private static UpdateCheck Compare(DateTimeOffset now, SelfContainer self, string? latest)
    {
        if (self.NewerImagePulled)
        {
            return new UpdateCheck(now, true, latest, null);
        }

        if (latest is null)
        {
            return new UpdateCheck(now, null, null, "The registry did not return a digest. The image may be private.");
        }

        if (self.LocalDigests.Count == 0)
        {
            return new UpdateCheck(now, null, latest, "The running image was not pulled from a registry, so it cannot be compared.");
        }

        return new UpdateCheck(now, !self.LocalDigests.Contains(latest), latest, null);
    }

    private async Task EnsureNothingIsRunningAsync(CancellationToken cancellationToken)
    {
        if (await host.IsUpdaterRunningAsync(cancellationToken))
        {
            throw DevHangarException.Conflict("An update is already in progress.");
        }

        var unfinished = await operations.ListUnfinishedAsync(cancellationToken);

        if (unfinished.Count > 0)
        {
            throw DevHangarException.Conflict($"{unfinished.Count} workspace operation(s) are still running. Update when they have finished.");
        }
    }

    private async Task BackUpDatabaseAsync(CancellationToken cancellationToken)
    {
        var directory = Path.Combine(options.DataDir, "backups");
        Directory.CreateDirectory(directory);

        var stamp = timeProvider.GetUtcNow().ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        await backup.BackupAsync(Path.Combine(directory, $"devhangar-{stamp}.db"), cancellationToken);

        var old = Directory.GetFiles(directory, "devhangar-*.db").OrderDescending(StringComparer.Ordinal).Skip(BackupsToKeep);

        foreach (var file in old)
        {
            File.Delete(file);
        }
    }

    private ImageReference ResolveUpdaterImage(ImageReference own)
    {
        var configured = ImageReference.Parse(options.UpdaterImage);

        return configured ?? own.WithRepositorySuffix(UpdaterSuffix);
    }

    private string ResultFilePath()
    {
        return Path.Combine(options.DataDir, "updates", ResultFileName);
    }

    private async Task<UpdateOutcome?> ReadLastOutcomeAsync(CancellationToken cancellationToken)
    {
        var path = ResultFilePath();

        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            var json = await File.ReadAllTextAsync(path, cancellationToken);

            return JsonSerializer.Deserialize<UpdateOutcome>(json, JsonOptions);
        }
        catch (Exception exception) when (exception is IOException or JsonException)
        {
            return null;
        }
    }

    private static int ParseHour(string? text, int fallback)
    {
        return int.TryParse(text, CultureInfo.InvariantCulture, out var hour) && IsHour(hour) ? hour : fallback;
    }

    private static bool IsHour(int hour)
    {
        return hour is >= 0 and <= 23;
    }
}
