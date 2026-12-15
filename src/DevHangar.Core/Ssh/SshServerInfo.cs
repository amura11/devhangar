namespace DevHangar.Core.Ssh;

/// <param name="Enabled">False when DEVHANGAR_SSH_PORT is 0.</param>
/// <param name="User">The account to log in as.</param>
/// <param name="HostKeyFingerprint">To compare with what an SSH client shows the first time it connects.</param>
public record SshServerInfo(
    bool Enabled,
    bool Running,
    string? Error,
    int Port,
    string User,
    string DefaultAlias,
    string? HostKeyFingerprint,
    IReadOnlyList<AuthorizedKey> Keys);
