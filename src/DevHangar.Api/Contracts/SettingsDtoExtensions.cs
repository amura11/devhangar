using DevHangar.Core.Settings;

namespace DevHangar.Api.Contracts;

public static class SettingsDtoExtensions
{
    public static SettingsDto ToDto(this AppSettings settings)
    {
        return new SettingsDto(
            settings.SshHostAlias,
            settings.DefaultGitName,
            settings.DefaultGitEmail,
            settings.IdleStopEnabled,
            settings.IdleStopMinutes,
            settings.ConfigStoreRemoteUrl,
            settings.ConfigStoreCredentialId,
            settings.ConfigStorePushIntervalHours);
    }

    public static AppSettings ToDomain(this SettingsDto dto)
    {
        return new AppSettings(
            dto.SshHostAlias,
            dto.DefaultGitName,
            dto.DefaultGitEmail,
            dto.IdleStopEnabled,
            dto.IdleStopMinutes,
            dto.ConfigStoreRemoteUrl,
            dto.ConfigStoreCredentialId,
            dto.ConfigStorePushIntervalHours);
    }
}
