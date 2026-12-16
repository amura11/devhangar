using DevHangar.Core.Abstractions;
using Microsoft.Extensions.Logging;

namespace DevHangar.Core.Infrastructure;

/// <summary>
/// Sends a process's output to the application log, for processes that run as long as DevHangar does.
/// </summary>
public sealed class LoggerLogSink(ILogger logger) : ILogSink
{
    public void Write(LogLine line)
    {
        logger.LogInformation("{Line}", line.Text);
    }
}
