using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Infrastructure;

/// <summary>
/// The environment git runs with: strict host-key checking against DevHangar's own known_hosts, no prompts,
/// the credential's key or the SSH agent, and an askpass helper when a token is used.
/// </summary>
public static class GitProcessEnvironment
{
    public static Dictionary<string, string> Build(DevHangarOptions options, GitAuth? auth, GitAuthFiles files)
    {
        var knownHostsPath = Path.Combine(options.DataDir, "ssh", "known_hosts");
        Directory.CreateDirectory(Path.GetDirectoryName(knownHostsPath)!);

        // Host keys are confirmed by the user in the UI first (trust on first use), so unknown hosts are refused here.
        var sshCommand = $"ssh -o UserKnownHostsFile=\"{knownHostsPath}\" -o StrictHostKeyChecking=yes -o BatchMode=yes";

        if (files.KeyFile is not null)
        {
            // Only the credential's own key is offered, never whatever an agent happens to hold.
            sshCommand += $" -i \"{files.KeyFile.Path}\" -o IdentitiesOnly=yes";
        }

        var environment = new Dictionary<string, string>
        {
            ["GIT_SSH_COMMAND"] = sshCommand,
            ["GIT_TERMINAL_PROMPT"] = "0",
        };

        if (!string.IsNullOrEmpty(options.SshAuthSock) && files.KeyFile is null)
        {
            environment["SSH_AUTH_SOCK"] = options.SshAuthSock;
        }

        if (auth is not null && files.AskPass is not null)
        {
            environment["GIT_ASKPASS"] = files.AskPass.Path;
            environment[AskPassScript.UsernameVariable] = auth.Username;
            environment[AskPassScript.TokenVariable] = auth.Token;
        }

        return environment;
    }
}
