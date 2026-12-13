using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Infrastructure;

public sealed class FileLogWriter : ILogWriter
{
    private readonly StreamWriter _writer;
    private readonly object _lock = new();

    public FileLogWriter(string path)
    {
        _writer = new StreamWriter(path, append: true) { AutoFlush = true };
    }

    public void Write(LogLine line)
    {
        var text = line.Channel == LogChannel.Stderr ? $"[err] {line.Text}" : line.Text;

        lock (_lock)
        {
            _writer.WriteLine(text);
        }
    }

    public void Dispose()
    {
        _writer.Dispose();
    }
}
