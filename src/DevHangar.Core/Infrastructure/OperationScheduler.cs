using System.Collections.Concurrent;
using System.Threading.Channels;
using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Infrastructure;

public sealed class OperationScheduler : IOperationScheduler
{
    private readonly Channel<Guid> _channel = Channel.CreateUnbounded<Guid>();
    private readonly ConcurrentDictionary<Guid, CancellationTokenSource> _running = new();

    public void Enqueue(Guid operationId)
    {
        _channel.Writer.TryWrite(operationId);
    }

    public IAsyncEnumerable<Guid> ReadAllAsync(CancellationToken cancellationToken)
    {
        return _channel.Reader.ReadAllAsync(cancellationToken);
    }

    public CancellationTokenSource BeginRun(Guid operationId, CancellationToken stoppingToken)
    {
        var source = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        _running[operationId] = source;

        return source;
    }

    public void EndRun(Guid operationId)
    {
        _running.TryRemove(operationId, out _);
    }

    public bool Cancel(Guid operationId)
    {
        var found = _running.TryGetValue(operationId, out var source);

        if (!found)
        {
            return false;
        }

        source!.Cancel();

        return true;
    }
}
