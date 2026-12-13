using DevHangar.Core.Abstractions;
using DevHangar.Core.Git;
using DevHangar.Core.Settings;

namespace DevHangar.Core.Backup;

public sealed class ConfigBackupService(
    IConfigStore configStore,
    ISettingsService settings,
    IGitAuthProvider authProvider) : IConfigBackupService
{
    public async Task PushAsync(CancellationToken cancellationToken)
    {
        var current = await settings.GetAsync(cancellationToken);
        var auth = await authProvider.GetAuthAsync(current.ConfigStoreCredentialId, cancellationToken);
        var log = new Infrastructure.StringLogSink();

        try
        {
            var pushed = await configStore.PushAsync(auth, log, cancellationToken);

            if (!pushed)
            {
                throw DevHangarException.Invalid("No Config Store remote is configured in Settings.");
            }
        }
        catch (DevHangarException exception) when (exception.Kind == DevHangarErrorKind.Failed)
        {
            throw new DevHangarException($"{exception.Message} {log}".Trim());
        }
    }
}
