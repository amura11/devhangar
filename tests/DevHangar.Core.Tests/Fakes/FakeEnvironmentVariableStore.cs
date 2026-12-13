using System.Collections.ObjectModel;
using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;

namespace DevHangar.Core.Tests.Fakes;

public sealed class FakeEnvironmentVariableStore : IEnvironmentVariableStore
{
    public Collection<EnvironmentVariable> Items { get; } = [];

    public Task<IReadOnlyList<EnvironmentVariable>> ListAsync(Guid? workspaceId, CancellationToken cancellationToken)
    {
        var matching = Items.Where(variable => variable.WorkspaceId == workspaceId).ToList();

        return Task.FromResult<IReadOnlyList<EnvironmentVariable>>(matching);
    }

    public Task<EnvironmentVariable?> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        return Task.FromResult(Items.FirstOrDefault(variable => variable.Id == id));
    }

    public void Add(EnvironmentVariable variable)
    {
        Items.Add(variable);
    }

    public void Remove(EnvironmentVariable variable)
    {
        Items.Remove(variable);
    }

    public Task SaveAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
