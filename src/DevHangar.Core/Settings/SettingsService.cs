using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;

namespace DevHangar.Core.Settings;

public sealed class SettingsService(ISettingsStore store) : ISettingsService
{
    public async Task<AppSettings> GetAsync(CancellationToken cancellationToken)
    {
        var alias = await store.GetAsync(Setting.SshHostAliasKey, cancellationToken);

        return new AppSettings(alias);
    }

    public async Task<AppSettings> UpdateAsync(AppSettings settings, CancellationToken cancellationToken)
    {
        var alias = settings.SshHostAlias?.Trim() ?? "";

        if (alias.Any(IsInvalidAliasCharacter))
        {
            throw DevHangarException.Invalid("The SSH host alias cannot contain spaces, '/' or '@'.");
        }

        await store.SetAsync(Setting.SshHostAliasKey, alias, cancellationToken);

        return new AppSettings(alias);
    }

    private static bool IsInvalidAliasCharacter(char character)
    {
        return char.IsWhiteSpace(character) || character == '/' || character == '@';
    }
}
