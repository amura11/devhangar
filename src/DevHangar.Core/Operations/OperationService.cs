using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;

namespace DevHangar.Core.Operations;

public sealed class OperationService(
    IOperationStore operations,
    IWorkspaceFileSystem fileSystem,
    IOperationScheduler scheduler) : IOperationService
{
    private const int RecentOperationCount = 50;

    public Task<IReadOnlyList<Operation>> ListAsync(Guid? workspaceId, CancellationToken cancellationToken)
    {
        return operations.ListRecentAsync(workspaceId, RecentOperationCount, cancellationToken);
    }

    public async Task<string> ReadLogAsync(Guid operationId, CancellationToken cancellationToken)
    {
        var operation = await operations.FindAsync(operationId, cancellationToken);

        if (operation is null)
        {
            throw DevHangarException.NotFound($"Operation '{operationId}' was not found.");
        }

        return fileSystem.ReadLog(operation.LogPath);
    }

    public bool Cancel(Guid operationId)
    {
        return scheduler.Cancel(operationId);
    }
}
