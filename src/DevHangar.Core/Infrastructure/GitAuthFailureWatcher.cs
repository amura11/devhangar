using DevHangar.Core.Abstractions;
using DevHangar.Core.Git;

namespace DevHangar.Core.Infrastructure;

/// <summary>
/// Passes git's output on to another sink and remembers the first sign that the remote refused access.
/// </summary>
public sealed class GitAuthFailureWatcher(ILogSink inner) : ILogSink
{
    public GitAuthFailureKind Failure { get; private set; } = GitAuthFailureKind.None;

    public void Write(LogLine line)
    {
        inner.Write(line);

        if (Failure != GitAuthFailureKind.None)
        {
            return;
        }

        Failure = GitAuthFailure.Detect(line.Text);
    }
}
