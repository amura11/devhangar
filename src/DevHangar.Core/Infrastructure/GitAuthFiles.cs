using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Infrastructure;

/// <summary>
/// The short-lived files one git command needs for its credential: an askpass helper for a token, or a key file
/// for an SSH key. Both are deleted when this is disposed.
/// </summary>
public sealed class GitAuthFiles : IDisposable
{
    private GitAuthFiles(AskPassScript? askPass, SshKeyFile? keyFile)
    {
        AskPass = askPass;
        KeyFile = keyFile;
    }

    public AskPassScript? AskPass { get; }

    public SshKeyFile? KeyFile { get; }

    public static GitAuthFiles Create(DevHangarOptions options, GitAuth? auth)
    {
        if (auth is null)
        {
            return new GitAuthFiles(null, null);
        }

        var directory = Path.Combine(options.DataDir, "tmp");

        if (auth.SshPrivateKey is not null)
        {
            return new GitAuthFiles(null, SshKeyFile.Create(directory, auth.SshPrivateKey));
        }

        return new GitAuthFiles(AskPassScript.Create(directory), null);
    }

    public void Dispose()
    {
        AskPass?.Dispose();
        KeyFile?.Dispose();
    }
}
