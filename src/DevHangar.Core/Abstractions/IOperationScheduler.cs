namespace DevHangar.Core.Abstractions;

public interface IOperationScheduler
{
    void Enqueue(Guid operationId);

    IAsyncEnumerable<Guid> ReadAllAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Registers a running operation so it can be cancelled. Dispose the result when the operation ends.
    /// </summary>
    CancellationTokenSource BeginRun(Guid operationId, CancellationToken stoppingToken);

    void EndRun(Guid operationId);

    bool Cancel(Guid operationId);
}
