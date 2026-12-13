using DevHangar.Core.Settings;

namespace DevHangar.Api.Contracts;

public static class SettingsDtoExtensions
{
    public static SettingsDto ToDto(this AppSettings settings)
    {
        return new SettingsDto(settings.SshHostAlias);
    }

    public static AppSettings ToDomain(this SettingsDto dto)
    {
        return new AppSettings(dto.SshHostAlias);
    }
}
