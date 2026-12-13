namespace DevHangar.Core.Settings;

/// <param name="IdleStopMinutes">How long a workspace must be idle before it is stopped, when idle stop is enabled.</param>
/// <param name="ConfigStorePushIntervalHours">Zero means the Config Store is only pushed by hand.</param>
public record AppSettings(
    string? SshHostAlias,
    string? DefaultGitName,
    string? DefaultGitEmail,
    bool IdleStopEnabled,
    int IdleStopMinutes,
    string? ConfigStoreRemoteUrl,
    Guid? ConfigStoreCredentialId,
    int ConfigStorePushIntervalHours)
{
    public const int DefaultIdleStopMinutes = 60;
}
