namespace DevHangar.Core.Abstractions;

/// <summary>
/// Writes a sentinel file into the data directory for the same-path self-check (design §5.2).
/// </summary>
public interface IDataDirectoryProbe
{
    /// <summary>
    /// Throws when the data directory is not writable.
    /// </summary>
    SentinelFile CreateSentinel();

    void Remove(SentinelFile sentinel);
}
