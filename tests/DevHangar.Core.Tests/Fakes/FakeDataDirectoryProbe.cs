using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Tests.Fakes;

public sealed class FakeDataDirectoryProbe : IDataDirectoryProbe
{
    public const string SentinelContent = "sentinel-content";

    public bool Removed { get; private set; }

    public SentinelFile CreateSentinel()
    {
        return new SentinelFile("/data/.selfcheck/x", "sentinel", SentinelContent);
    }

    public void Remove(SentinelFile sentinel)
    {
        Removed = true;
    }
}
