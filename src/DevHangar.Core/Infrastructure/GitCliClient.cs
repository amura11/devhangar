using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Infrastructure;

public sealed class GitCliClient(IProcessRunner processRunner, DevHangarOptions options) : IGitClient
{
    public async Task CloneAsync(
        string repoUrl,
        string? branch,
        string destinationDirectory,
        ILogSink log,
        CancellationToken cancellationToken)
    {
        var request = new ProcessRequest(
            "git",
            BuildCloneArguments(repoUrl, branch, destinationDirectory),
            Environment: BuildEnvironment());

        var result = await processRunner.RunAsync(request, log, cancellationToken);

        if (result.ExitCode != 0)
        {
            throw new DevHangarException($"git clone failed (exit code {result.ExitCode}).");
        }
    }

    private static List<string> BuildCloneArguments(string repoUrl, string? branch, string destinationDirectory)
    {
        var arguments = new List<string> { "clone", "--progress" };

        if (!string.IsNullOrWhiteSpace(branch))
        {
            arguments.Add("--branch");
            arguments.Add(branch);
        }

        arguments.Add("--");
        arguments.Add(repoUrl);
        arguments.Add(destinationDirectory);

        return arguments;
    }

    private Dictionary<string, string> BuildEnvironment()
    {
        var knownHostsPath = Path.Combine(options.DataDir, "ssh", "known_hosts");
        var knownHostsDirectory = Path.GetDirectoryName(knownHostsPath);
        Directory.CreateDirectory(knownHostsDirectory!);

        // accept-new records a host key on first use. Milestone 3 replaces this with an explicit confirmation in the UI.
        var sshCommand = $"ssh -o UserKnownHostsFile=\"{knownHostsPath}\" -o StrictHostKeyChecking=accept-new -o BatchMode=yes";

        var environment = new Dictionary<string, string>
        {
            ["GIT_SSH_COMMAND"] = sshCommand,
            ["GIT_TERMINAL_PROMPT"] = "0",
        };

        if (!string.IsNullOrEmpty(options.SshAuthSock))
        {
            environment["SSH_AUTH_SOCK"] = options.SshAuthSock;
        }

        return environment;
    }
}
