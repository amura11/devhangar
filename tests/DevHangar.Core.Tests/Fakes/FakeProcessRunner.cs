using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Tests.Fakes;

public sealed class FakeProcessRunner : IProcessRunner
{
    public int ExitCode { get; set; }

    public string Output { get; set; } = "tool 1.0";

    public Task<ProcessResult> RunAsync(ProcessRequest request, ILogSink log, CancellationToken cancellationToken)
    {
        return Task.FromResult(new ProcessResult(ExitCode, Output));
    }
}
