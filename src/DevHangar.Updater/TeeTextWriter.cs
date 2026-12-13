using System.Text;

namespace DevHangar.Updater;

/// <summary>
/// Writes to two places at once: the container's output, and a log file the new DevHangar can show.
/// </summary>
public sealed class TeeTextWriter(TextWriter first, TextWriter second) : TextWriter
{
    public override Encoding Encoding => first.Encoding;

    public override void Write(char value)
    {
        first.Write(value);
        second.Write(value);
    }

    public override void Flush()
    {
        first.Flush();
        second.Flush();
    }
}
