namespace DevHangar.Core.Abstractions;

public interface ILogSink
{
    void Write(LogLine line);
}
