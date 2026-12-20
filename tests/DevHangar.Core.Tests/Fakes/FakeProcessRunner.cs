using System.Collections.ObjectModel;
using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Tests.Fakes;

public sealed class FakeProcessRunner : IProcessRunner
{
    public int ExitCode { get; set; }

    public string Output { get; set; } = "tool 1.0";

    /// <summary>Lines written to the log sink while the process "runs", as git's stderr would be.</summary>
    public IReadOnlyList<string> LogLines { get; set; } = [];

    public Collection<ProcessRequest> Requests { get; } = [];

    public Task<ProcessResult> RunAsync(ProcessRequest request, ILogSink log, CancellationToken cancellationToken)
    {
        Requests.Add(request);

        foreach (var text in LogLines)
        {
            log.Write(new LogLine(LogChannel.Stdout, text));
        }

        return Task.FromResult(new ProcessResult(ExitCode, Output));
    }
}
