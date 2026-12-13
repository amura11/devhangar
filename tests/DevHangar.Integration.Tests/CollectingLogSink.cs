using System.Collections.ObjectModel;
using DevHangar.Core.Abstractions;

namespace DevHangar.Integration.Tests;

public sealed class CollectingLogSink : ILogSink
{
    public Collection<LogLine> Lines { get; } = [];

    public void Write(LogLine line)
    {
        Lines.Add(line);
    }
}
