namespace DevHangar.Core.Ssh;

/// <summary>
/// What the background service reports about the built-in SSH server, for the UI and the self-checks.
/// </summary>
public sealed class SshServerStatus
{
    public bool Running { get; set; }

    public string? Error { get; set; }

    public string? HostKeyFingerprint { get; set; }
}
