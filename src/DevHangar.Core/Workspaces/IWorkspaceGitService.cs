using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Workspaces;

public interface IWorkspaceGitService
{
    /// <summary>
    /// The branch and the dirty, ahead and behind indicators (design §4.4). With <paramref name="fetchFirst"/>
    /// the remote is fetched so that "behind" is current. Without it, the answer reflects the last fetch.
    /// </summary>
    Task<GitStatus> GetStatusAsync(string idOrSlug, bool fetchFirst, CancellationToken cancellationToken);
}
