using System.Collections.ObjectModel;
using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;

namespace DevHangar.Core.Tests.Fakes;

public sealed class FakeCredentialStore : ICredentialStore
{
    public Collection<GitCredential> Items { get; } = [];

    public Task<IReadOnlyList<GitCredential>> ListAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult<IReadOnlyList<GitCredential>>(Items.ToList());
    }

    public Task<GitCredential?> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        return Task.FromResult(Items.FirstOrDefault(credential => credential.Id == id));
    }

    public void Add(GitCredential credential)
    {
        Items.Add(credential);
    }

    public void Remove(GitCredential credential)
    {
        Items.Remove(credential);
    }

    public Task SaveAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
