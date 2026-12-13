namespace DevHangar.Core.Abstractions;

public enum LogChannel
{
    Stdout,
    Stderr,
}

public readonly record struct LogLine(LogChannel Channel, string Text);
