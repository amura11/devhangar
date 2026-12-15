namespace DevHangar.Core.Infrastructure;

/// <summary>
/// A private key written to a short-lived file for one git command, readable only by the current user.
/// </summary>
public sealed class SshKeyFile : IDisposable
{
    private SshKeyFile(string path)
    {
        Path = path;
    }

    public string Path { get; }

    public static SshKeyFile Create(string directory, string privateKey)
    {
        Directory.CreateDirectory(directory);

        var path = System.IO.Path.Combine(directory, $"key-{Guid.NewGuid():N}");
        WritePrivate(path, privateKey);

        return new SshKeyFile(path);
    }

    /// <summary>
    /// Writes the key with owner-only permissions from the start, and with the trailing newline OpenSSH requires.
    /// </summary>
    public static void WritePrivate(string path, string privateKey)
    {
        var text = privateKey.Replace("\r\n", "\n", StringComparison.Ordinal).Trim() + "\n";

        var options = new FileStreamOptions
        {
            Mode = FileMode.CreateNew,
            Access = FileAccess.Write,
        };

        if (!OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        }

        using var stream = new FileStream(path, options);
        using var writer = new StreamWriter(stream);
        writer.Write(text);
    }

    public void Dispose()
    {
        File.Delete(Path);
    }
}
