namespace DevHangar.Core.Abstractions;

/// <summary>
/// Runs an external process, streaming its output to a log sink as it arrives.
/// </summary>
public interface IProcessRunner
{
    Task<ProcessResult> RunAsync(ProcessRequest request, ILogSink log, CancellationToken cancellationToken);
}
