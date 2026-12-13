using DevHangar.Core.Domain;

namespace DevHangar.Core.Abstractions;

public interface IOperationStore
{
    Task<IReadOnlyList<Operation>> ListRecentAsync(Guid? workspaceId, int count, CancellationToken cancellationToken);

    Task<Operation?> FindAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Operation>> ListUnfinishedAsync(CancellationToken cancellationToken);

    void Add(Operation operation);

    void RemoveForWorkspaceExcept(Guid workspaceId, Guid keepOperationId);

    Task SaveAsync(CancellationToken cancellationToken);
}
