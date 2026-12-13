using System.Collections.ObjectModel;
using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;

namespace DevHangar.Core.Tests.Fakes;

public sealed class FakeOperationStore : IOperationStore
{
    public Collection<Operation> Items { get; } = [];

    public Task<IReadOnlyList<Operation>> ListRecentAsync(Guid? workspaceId, int count, CancellationToken cancellationToken)
    {
        var matching = Items.Where(operation => workspaceId is null || operation.WorkspaceId == workspaceId);

        return Task.FromResult<IReadOnlyList<Operation>>(matching.Take(count).ToList());
    }

    public Task<Operation?> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        return Task.FromResult(Items.FirstOrDefault(operation => operation.Id == id));
    }

    public Task<IReadOnlyList<Operation>> ListUnfinishedAsync(CancellationToken cancellationToken)
    {
        var unfinished = Items.Where(operation => operation.State is OperationState.Queued or OperationState.Running);

        return Task.FromResult<IReadOnlyList<Operation>>(unfinished.ToList());
    }

    public void Add(Operation operation)
    {
        Items.Add(operation);
    }

    public void RemoveForWorkspaceExcept(Guid workspaceId, Guid keepOperationId)
    {
        var others = Items
            .Where(operation => operation.WorkspaceId == workspaceId && operation.Id != keepOperationId)
            .ToList();

        foreach (var operation in others)
        {
            Items.Remove(operation);
        }
    }

    public Task SaveAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
