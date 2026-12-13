using DevHangar.Core.Updates;
using Microsoft.EntityFrameworkCore;

namespace DevHangar.Data;

public sealed class SqliteDatabaseBackup(DevHangarDb db) : IDatabaseBackup
{
    public async Task BackupAsync(string destinationFile, CancellationToken cancellationToken)
    {
        if (File.Exists(destinationFile))
        {
            File.Delete(destinationFile);
        }

        // VACUUM INTO writes a consistent copy even while the database is in use. The path is built by us, never by a user.
        var escaped = destinationFile.Replace("'", "''", StringComparison.Ordinal);

#pragma warning disable EF1002 // The statement cannot take a parameter for the file name, and the value is escaped above.
        await db.Database.ExecuteSqlRawAsync($"VACUUM INTO '{escaped}'", cancellationToken);
#pragma warning restore EF1002
    }
}
