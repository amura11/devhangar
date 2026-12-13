using DevHangar.Core.Domain;

namespace DevHangar.Core.Operations;

public interface IOperationService
{
    Task<IReadOnlyList<Operation>> ListAsync(Guid? workspaceId, CancellationToken cancellationToken);

    Task<string> ReadLogAsync(Guid operationId, CancellationToken cancellationToken);

    /// <summary>
    /// Returns false when the operation is not currently running.
    /// </summary>
    bool Cancel(Guid operationId);
}
