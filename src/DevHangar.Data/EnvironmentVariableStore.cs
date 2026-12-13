using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;
using Microsoft.EntityFrameworkCore;

namespace DevHangar.Data;

public sealed class EnvironmentVariableStore(DevHangarDb db) : IEnvironmentVariableStore
{
    public async Task<IReadOnlyList<EnvironmentVariable>> ListAsync(Guid? workspaceId, CancellationToken cancellationToken)
    {
        return await db.EnvironmentVariables
            .Where(variable => variable.WorkspaceId == workspaceId)
            .OrderBy(variable => variable.Name)
            .ToListAsync(cancellationToken);
    }

    public Task<EnvironmentVariable?> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        return db.EnvironmentVariables.FirstOrDefaultAsync(variable => variable.Id == id, cancellationToken);
    }

    public void Add(EnvironmentVariable variable)
    {
        db.EnvironmentVariables.Add(variable);
    }

    public void Remove(EnvironmentVariable variable)
    {
        db.EnvironmentVariables.Remove(variable);
    }

    public async Task SaveAsync(CancellationToken cancellationToken)
    {
        await db.SaveChangesAsync(cancellationToken);
    }
}
