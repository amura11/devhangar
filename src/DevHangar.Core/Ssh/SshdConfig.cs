using System.Globalization;

namespace DevHangar.Core.Ssh;

/// <summary>
/// The sshd_config of the built-in SSH server. Only keys can log in, only the user DevHangar runs as, and TCP
/// forwarding is on because VS Code's Remote-SSH needs it.
/// </summary>
public static class SshdConfig
{
    public const string DirectoryName = "ssh";
    public const string ConfigFileName = "sshd_config";
    public const string HostKeyFileName = "ssh_host_ed25519_key";
    public const string AuthorizedKeysFileName = "authorized_keys";

    public static string DirectoryFor(DevHangarOptions options)
    {
        return Path.Combine(options.DataDir, DirectoryName);
    }

    public static string Build(DevHangarOptions options)
    {
        var directory = DirectoryFor(options);
        var hostKey = Path.Combine(directory, HostKeyFileName);
        var authorizedKeys = Path.Combine(directory, AuthorizedKeysFileName);
        var port = options.SshPort.ToString(CultureInfo.InvariantCulture);

        // StrictModes is off because the data directory is normally group-writable (setgid), which sshd would
        // otherwise refuse as an unsafe place for authorized_keys.
        return $"""
            Port {port}
            ListenAddress 0.0.0.0
            HostKey {hostKey}
            PidFile none
            AuthorizedKeysFile {authorizedKeys}
            StrictModes no
            PubkeyAuthentication yes
            PasswordAuthentication no
            KbdInteractiveAuthentication no
            UsePAM no
            AllowTcpForwarding yes
            PermitTTY yes
            SetEnv PATH=/usr/local/bin:/usr/bin:/bin
            Subsystem sftp internal-sftp
            LogLevel INFO

            """;
    }
}
