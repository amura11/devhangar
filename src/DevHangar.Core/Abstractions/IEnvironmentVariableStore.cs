using DevHangar.Core.Domain;

namespace DevHangar.Core.Abstractions;

public interface IEnvironmentVariableStore
{
    /// <summary>
    /// The variables of one scope: a workspace's own, or the global ones when the id is null.
    /// </summary>
    Task<IReadOnlyList<EnvironmentVariable>> ListAsync(Guid? workspaceId, CancellationToken cancellationToken);

    Task<EnvironmentVariable?> FindAsync(Guid id, CancellationToken cancellationToken);

    void Add(EnvironmentVariable variable);

    void Remove(EnvironmentVariable variable);

    Task SaveAsync(CancellationToken cancellationToken);
}
