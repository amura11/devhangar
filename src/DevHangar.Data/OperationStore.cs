using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;
using Microsoft.EntityFrameworkCore;

namespace DevHangar.Data;

public sealed class OperationStore(DevHangarDb db) : IOperationStore
{
    public async Task<IReadOnlyList<Operation>> ListRecentAsync(Guid? workspaceId, int count, CancellationToken cancellationToken)
    {
        var query = db.Operations.AsNoTracking();

        if (workspaceId is not null)
        {
            query = query.Where(operation => operation.WorkspaceId == workspaceId);
        }

        // QueuedAt is stored as sortable text, so ordering happens in SQL.
        return await query
            .OrderByDescending(operation => operation.QueuedAt)
            .Take(count)
            .ToListAsync(cancellationToken);
    }

    public Task<Operation?> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        return db.Operations.FirstOrDefaultAsync(operation => operation.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Operation>> ListUnfinishedAsync(CancellationToken cancellationToken)
    {
        return await db.Operations
            .Where(operation => operation.State == OperationState.Queued || operation.State == OperationState.Running)
            .ToListAsync(cancellationToken);
    }

    public void Add(Operation operation)
    {
        db.Operations.Add(operation);
    }

    public void RemoveForWorkspaceExcept(Guid workspaceId, Guid keepOperationId)
    {
        var others = db.Operations
            .Where(operation => operation.WorkspaceId == workspaceId && operation.Id != keepOperationId)
            .ToList();

        db.Operations.RemoveRange(others);
    }

    public async Task SaveAsync(CancellationToken cancellationToken)
    {
        await db.SaveChangesAsync(cancellationToken);
    }
}
