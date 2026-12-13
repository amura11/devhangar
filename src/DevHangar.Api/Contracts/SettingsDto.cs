namespace DevHangar.Api.Contracts;

public record SettingsDto(
    string? SshHostAlias,
    string? DefaultGitName,
    string? DefaultGitEmail,
    bool IdleStopEnabled,
    int IdleStopMinutes,
    string? ConfigStoreRemoteUrl,
    Guid? ConfigStoreCredentialId,
    int ConfigStorePushIntervalHours);
