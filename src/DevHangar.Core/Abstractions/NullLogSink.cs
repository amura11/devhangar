namespace DevHangar.Core.Abstractions;

public sealed class NullLogSink : ILogSink
{
    public static NullLogSink Instance { get; } = new();

    public void Write(LogLine line)
    {
    }
}
