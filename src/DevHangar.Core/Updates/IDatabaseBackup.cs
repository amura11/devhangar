namespace DevHangar.Core.Updates;

public interface IDatabaseBackup
{
    /// <summary>
    /// Writes a consistent copy of the database to the given file.
    /// </summary>
    Task BackupAsync(string destinationFile, CancellationToken cancellationToken);
}
