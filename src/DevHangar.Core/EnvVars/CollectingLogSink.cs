using DevHangar.Core.Abstractions;

namespace DevHangar.Core.EnvVars;

/// <summary>
/// Remembers the first error line written to it, so a caller that wants a failure (not just a log entry) can throw it.
/// </summary>
public sealed class CollectingLogSink : ILogSink
{
    public bool HasErrors { get; private set; }

    public string FirstError { get; private set; } = "";

    public void Write(LogLine line)
    {
        if (line.Channel == LogChannel.Stderr && !HasErrors)
        {
            HasErrors = true;
            FirstError = line.Text;
        }
    }
}
