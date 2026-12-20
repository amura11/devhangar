using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Git;

/// <summary>
/// Recognises the lines git prints when a remote refuses access, and turns them into advice the user can act on.
/// </summary>
public static class GitAuthFailure
{
    public static GitAuthFailureKind Detect(string line)
    {
        if (line.Contains("could not read Username", StringComparison.OrdinalIgnoreCase)
            || line.Contains("could not read Password", StringComparison.OrdinalIgnoreCase))
        {
            return GitAuthFailureKind.HttpLoginRequired;
        }

        if (line.Contains("Authentication failed for", StringComparison.OrdinalIgnoreCase))
        {
            return GitAuthFailureKind.HttpLoginRejected;
        }

        if (line.Contains("Permission denied (publickey", StringComparison.OrdinalIgnoreCase))
        {
            return GitAuthFailureKind.SshKeyRejected;
        }

        return GitAuthFailureKind.None;
    }

    public static string? Hint(GitAuthFailureKind kind, GitAuth? auth)
    {
        var usesSshKey = auth?.SshPrivateKey is not null;

        switch (kind)
        {
            case GitAuthFailureKind.HttpLoginRequired when usesSshKey:
                return "The server asked for a login, but the workspace's credential is an SSH key, which only works with an SSH URL. Use the repository's SSH URL, or a token credential.";

            case GitAuthFailureKind.HttpLoginRequired:
                return "The server asked for a login. If the repository is private, add a token credential for its host and choose it when creating the workspace. Check the URL too: some hosts ask for a login when a repository does not exist.";

            case GitAuthFailureKind.HttpLoginRejected:
                return "The server rejected the credential. Check that the token has not expired, that it can read this repository, and that the username is right.";

            case GitAuthFailureKind.SshKeyRejected when usesSshKey:
                return "The SSH server rejected the credential's key. Check that its public key is added to your account on the git host.";

            case GitAuthFailureKind.SshKeyRejected when auth is not null:
                return "The SSH server refused the login, and the workspace's credential is a token, which only works with an HTTPS URL. Use the repository's HTTPS URL, or an SSH key credential.";

            case GitAuthFailureKind.SshKeyRejected:
                return "The SSH server refused the login. Add an SSH key credential for this host and choose it when creating the workspace, or load a key into the SSH agent.";

            default:
                return null;
        }
    }
}
