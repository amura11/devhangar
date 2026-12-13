using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Operations;

/// <summary>
/// Writes each line to the operation's log file and pushes it to live subscribers.
/// </summary>
public sealed class EventLogSink(Guid operationId, ILogSink fileLog, IOperationEvents events) : ILogSink
{
    public void Write(LogLine line)
    {
        fileLog.Write(line);

        // Live delivery is best-effort; the log file is the record.
        _ = events.OperationLogAsync(operationId, line);
    }
}
