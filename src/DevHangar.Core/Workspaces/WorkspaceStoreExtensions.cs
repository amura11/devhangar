using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;

namespace DevHangar.Core.Workspaces;

public static class WorkspaceStoreExtensions
{
    public static async Task<Workspace> RequireAsync(this IWorkspaceStore store, string idOrSlug, CancellationToken cancellationToken)
    {
        var workspace = await store.FindByIdOrSlugAsync(idOrSlug, cancellationToken);

        if (workspace is null)
        {
            throw DevHangarException.NotFound($"Workspace '{idOrSlug}' was not found.");
        }

        return workspace;
    }
}
