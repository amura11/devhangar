using System.Collections.ObjectModel;
using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;

namespace DevHangar.Core.Tests.Fakes;

public sealed class FakeWorkspaceStore : IWorkspaceStore
{
    public Collection<Workspace> Items { get; } = [];

    public Task<IReadOnlyList<Workspace>> ListAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult<IReadOnlyList<Workspace>>(Items.ToList());
    }

    public Task<Workspace?> FindByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return Task.FromResult(Items.FirstOrDefault(workspace => workspace.Id == id));
    }

    public Task<Workspace?> FindByIdOrSlugAsync(string idOrSlug, CancellationToken cancellationToken)
    {
        var found = Items.FirstOrDefault(workspace => workspace.Slug == idOrSlug || workspace.Id.ToString() == idOrSlug);

        return Task.FromResult(found);
    }

    public Task<bool> SlugExistsAsync(string slug, CancellationToken cancellationToken)
    {
        return Task.FromResult(Items.Any(workspace => workspace.Slug == slug));
    }

    public Task<bool> AnyUsingCredentialAsync(Guid credentialId, CancellationToken cancellationToken)
    {
        return Task.FromResult(Items.Any(workspace => workspace.CredentialId == credentialId));
    }

    public void Add(Workspace workspace)
    {
        Items.Add(workspace);
    }

    public void Remove(Workspace workspace)
    {
        Items.Remove(workspace);
    }

    public Task SaveAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
