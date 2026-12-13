using System.Globalization;
using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;
using DevHangar.Core.Git;

namespace DevHangar.Core.Settings;

public sealed class SettingsService(ISettingsStore store, IHostKeyService hostKeys, IConfigStore configStore) : ISettingsService
{
    public async Task<AppSettings> GetAsync(CancellationToken cancellationToken)
    {
        var idleMinutes = await ReadIntAsync(Setting.IdleStopMinutesKey, AppSettings.DefaultIdleStopMinutes, cancellationToken);
        var pushHours = await ReadIntAsync(Setting.ConfigStorePushIntervalHoursKey, 0, cancellationToken);
        var idleEnabled = await store.GetAsync(Setting.IdleStopEnabledKey, cancellationToken);
        var credentialText = await store.GetAsync(Setting.ConfigStoreCredentialIdKey, cancellationToken);

        return new AppSettings(
            await store.GetAsync(Setting.SshHostAliasKey, cancellationToken),
            await store.GetAsync(Setting.DefaultGitNameKey, cancellationToken),
            await store.GetAsync(Setting.DefaultGitEmailKey, cancellationToken),
            idleEnabled == "true",
            idleMinutes,
            await store.GetAsync(Setting.ConfigStoreRemoteUrlKey, cancellationToken),
            Guid.TryParse(credentialText, out var credentialId) ? credentialId : null,
            pushHours);
    }

    public async Task<AppSettings> UpdateAsync(AppSettings settings, CancellationToken cancellationToken)
    {
        var alias = settings.SshHostAlias?.Trim() ?? "";

        if (alias.Any(IsInvalidAliasCharacter))
        {
            throw DevHangarException.Invalid("The SSH host alias cannot contain spaces, '/' or '@'.");
        }

        if (settings.IdleStopMinutes < 1 || settings.ConfigStorePushIntervalHours < 0)
        {
            throw DevHangarException.Invalid("Idle minutes must be at least 1 and the push interval cannot be negative.");
        }

        var remote = settings.ConfigStoreRemoteUrl?.Trim() ?? "";
        await EnsureRemoteIsUsableAsync(remote, cancellationToken);

        await store.SetAsync(Setting.SshHostAliasKey, alias, cancellationToken);
        await store.SetAsync(Setting.DefaultGitNameKey, SingleLine(settings.DefaultGitName), cancellationToken);
        await store.SetAsync(Setting.DefaultGitEmailKey, SingleLine(settings.DefaultGitEmail), cancellationToken);
        await store.SetAsync(Setting.IdleStopEnabledKey, settings.IdleStopEnabled ? "true" : "false", cancellationToken);
        await store.SetAsync(Setting.IdleStopMinutesKey, settings.IdleStopMinutes.ToString(CultureInfo.InvariantCulture), cancellationToken);
        await store.SetAsync(Setting.ConfigStoreRemoteUrlKey, remote, cancellationToken);
        await store.SetAsync(Setting.ConfigStoreCredentialIdKey, settings.ConfigStoreCredentialId?.ToString() ?? "", cancellationToken);
        await store.SetAsync(Setting.ConfigStorePushIntervalHoursKey, settings.ConfigStorePushIntervalHours.ToString(CultureInfo.InvariantCulture), cancellationToken);

        await configStore.SetRemoteAsync(remote.Length == 0 ? null : remote, cancellationToken);

        return await GetAsync(cancellationToken);
    }

    private async Task EnsureRemoteIsUsableAsync(string remote, CancellationToken cancellationToken)
    {
        if (remote.Length == 0)
        {
            return;
        }

        if (remote.StartsWith('-') || remote.Any(char.IsWhiteSpace))
        {
            throw DevHangarException.Invalid("The Config Store remote is not a valid git URL.");
        }

        var check = await hostKeys.CheckAsync(remote, cancellationToken);

        if (check.UsesSsh && !check.IsTrusted)
        {
            throw DevHangarException.Invalid($"The SSH host key of {check.Host} has not been confirmed yet.");
        }
    }

    private async Task<int> ReadIntAsync(string key, int fallback, CancellationToken cancellationToken)
    {
        var text = await store.GetAsync(key, cancellationToken);

        return int.TryParse(text, CultureInfo.InvariantCulture, out var value) ? value : fallback;
    }

    private static string SingleLine(string? text)
    {
        var trimmed = text?.Trim() ?? "";

        if (trimmed.Contains('\n', StringComparison.Ordinal) || trimmed.Contains('\r', StringComparison.Ordinal))
        {
            throw DevHangarException.Invalid("Git identity must be a single line.");
        }

        return trimmed;
    }

    private static bool IsInvalidAliasCharacter(char character)
    {
        return char.IsWhiteSpace(character) || character == '/' || character == '@';
    }
}
