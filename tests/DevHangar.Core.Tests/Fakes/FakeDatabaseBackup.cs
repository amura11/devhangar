using System.Collections.ObjectModel;
using DevHangar.Core.Updates;

namespace DevHangar.Core.Tests.Fakes;

public sealed class FakeDatabaseBackup : IDatabaseBackup
{
    public Collection<string> Files { get; } = [];

    public Task BackupAsync(string destinationFile, CancellationToken cancellationToken)
    {
        Files.Add(destinationFile);

        return File.WriteAllTextAsync(destinationFile, "db", cancellationToken);
    }
}
