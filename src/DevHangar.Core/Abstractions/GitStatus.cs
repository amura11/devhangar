namespace DevHangar.Core.Abstractions;

/// <summary>
/// A snapshot of a workspace's repository. LastCommit is null when the branch has no commits yet.
/// </summary>
public record GitStatus(string? Branch, int ChangedFileCount, int Ahead, int Behind, bool HasUpstream, GitCommit? LastCommit)
{
    public bool IsDirty => ChangedFileCount > 0;
}
