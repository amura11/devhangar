using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Infrastructure;

public sealed class DataDirectoryProbe(DevHangarOptions options) : IDataDirectoryProbe
{
    public SentinelFile CreateSentinel()
    {
        var directory = Path.Combine(options.DataDir, ".selfcheck", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);

        var content = Guid.NewGuid().ToString("N");
        File.WriteAllText(Path.Combine(directory, "sentinel"), content);

        return new SentinelFile(directory, "sentinel", content);
    }

    public void Remove(SentinelFile sentinel)
    {
        if (Directory.Exists(sentinel.Directory))
        {
            Directory.Delete(sentinel.Directory, recursive: true);
        }
    }
}
