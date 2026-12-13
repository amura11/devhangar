namespace DevHangar.Core.Backup;

public interface IConfigBackupService
{
    /// <summary>
    /// Pushes the Config Store to its remote with the credential chosen in Settings. Throws when no remote is set.
    /// </summary>
    Task PushAsync(CancellationToken cancellationToken);
}
