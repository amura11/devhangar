namespace DevHangar.Core.Infrastructure;

/// <summary>
/// A short-lived GIT_ASKPASS helper (design §7.2). The script holds no secret: it echoes values from the
/// environment of the git process, so the token is never written to disk or into a remote URL.
/// </summary>
public sealed class AskPassScript : IDisposable
{
    public const string UsernameVariable = "DEVHANGAR_GIT_USERNAME";
    public const string TokenVariable = "DEVHANGAR_GIT_TOKEN";

    private const string Script = $$"""
        #!/bin/sh
        case "$1" in
          Username*) printf '%s\n' "${{UsernameVariable}}" ;;
          *) printf '%s\n' "${{TokenVariable}}" ;;
        esac
        """;

    private AskPassScript(string path)
    {
        Path = path;
    }

    public string Path { get; }

    public static AskPassScript Create(string directory)
    {
        Directory.CreateDirectory(directory);

        var path = System.IO.Path.Combine(directory, $"askpass-{Guid.NewGuid():N}.sh");
        File.WriteAllText(path, Script + "\n");
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        return new AskPassScript(path);
    }

    public void Dispose()
    {
        if (File.Exists(Path))
        {
            File.Delete(Path);
        }
    }
}
