using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;
using Microsoft.EntityFrameworkCore;

namespace DevHangar.Data;

public sealed class WorkspaceStore(DevHangarDb db) : IWorkspaceStore
{
    public async Task<IReadOnlyList<Workspace>> ListAsync(CancellationToken cancellationToken)
    {
        return await db.Workspaces
            .AsNoTracking()
            .OrderBy(workspace => workspace.DisplayName)
            .ToListAsync(cancellationToken);
    }

    public Task<Workspace?> FindByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return db.Workspaces.FirstOrDefaultAsync(workspace => workspace.Id == id, cancellationToken);
    }

    public async Task<Workspace?> FindByIdOrSlugAsync(string idOrSlug, CancellationToken cancellationToken)
    {
        var isId = Guid.TryParse(idOrSlug, out var id);

        if (isId)
        {
            return await FindByIdAsync(id, cancellationToken);
        }

        return await db.Workspaces.FirstOrDefaultAsync(workspace => workspace.Slug == idOrSlug, cancellationToken);
    }

    public Task<bool> SlugExistsAsync(string slug, CancellationToken cancellationToken)
    {
        return db.Workspaces.AnyAsync(workspace => workspace.Slug == slug, cancellationToken);
    }

    public Task<bool> AnyUsingCredentialAsync(Guid credentialId, CancellationToken cancellationToken)
    {
        return db.Workspaces.AnyAsync(workspace => workspace.CredentialId == credentialId, cancellationToken);
    }

    public void Add(Workspace workspace)
    {
        db.Workspaces.Add(workspace);
    }

    public void Remove(Workspace workspace)
    {
        db.Workspaces.Remove(workspace);
    }

    public async Task SaveAsync(CancellationToken cancellationToken)
    {
        await db.SaveChangesAsync(cancellationToken);
    }
}
