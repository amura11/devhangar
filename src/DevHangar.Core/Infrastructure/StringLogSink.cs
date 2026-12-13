using System.Text;
using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Infrastructure;

/// <summary>
/// Collects process output so a failure can quote it.
/// </summary>
public sealed class StringLogSink : ILogSink
{
    private readonly StringBuilder _text = new();
    private readonly object _lock = new();

    public void Write(LogLine line)
    {
        lock (_lock)
        {
            _text.AppendLine(line.Text);
        }
    }

    public override string ToString()
    {
        lock (_lock)
        {
            return _text.ToString().Trim();
        }
    }
}
