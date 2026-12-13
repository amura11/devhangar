using System.Collections.ObjectModel;
using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Tests.Fakes;

public sealed class FakeOperationScheduler : IOperationScheduler
{
    public Collection<Guid> Enqueued { get; } = [];

    public void Enqueue(Guid operationId)
    {
        Enqueued.Add(operationId);
    }

    public IAsyncEnumerable<Guid> ReadAllAsync(CancellationToken cancellationToken)
    {
        throw new NotSupportedException();
    }

    public CancellationTokenSource BeginRun(Guid operationId, CancellationToken stoppingToken)
    {
        return new CancellationTokenSource();
    }

    public void EndRun(Guid operationId)
    {
    }

    public bool Cancel(Guid operationId)
    {
        return false;
    }
}
