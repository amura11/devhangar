using DevHangar.Core.Abstractions;
using DevHangar.Core.Git;

namespace DevHangar.Core.Workspaces;

public sealed class WorkspaceGitService(
    IWorkspaceStore workspaces,
    IWorkspaceFileSystem fileSystem,
    IGitClient git,
    IGitAuthProvider authProvider) : IWorkspaceGitService
{
    public async Task<GitStatus> GetStatusAsync(string idOrSlug, bool fetchFirst, CancellationToken cancellationToken)
    {
        var workspace = await workspaces.RequireAsync(idOrSlug, cancellationToken);

        if (!fileSystem.IsCloned(workspace.Slug))
        {
            throw DevHangarException.Conflict("The repository has not been cloned yet.");
        }

        var repoDirectory = fileSystem.GetRepoDirectory(workspace.Slug);

        if (fetchFirst)
        {
            var auth = await authProvider.GetAuthAsync(workspace, cancellationToken);
            await git.FetchAsync(repoDirectory, auth, NullLogSink.Instance, cancellationToken);
        }

        return await git.GetStatusAsync(repoDirectory, cancellationToken);
    }
}
