using System.Globalization;
using DevHangar.Core.Abstractions;
using DevHangar.Core.Git;

namespace DevHangar.Core.Infrastructure;

public sealed class GitCliClient(IProcessRunner processRunner, DevHangarOptions options) : IGitClient
{
    private const char FieldSeparator = '\u001f';

    private const string LastCommitFormat = "--format=%H%x1f%s%x1f%cI";

    public async Task CloneAsync(
        string repoUrl,
        string? branch,
        string destinationDirectory,
        GitAuth? auth,
        ILogSink log,
        CancellationToken cancellationToken)
    {
        var arguments = BuildCloneArguments(repoUrl, branch, destinationDirectory);

        await RunGitAsync(arguments, workingDirectory: null, auth, log, "git clone", cancellationToken);
    }

    public async Task FetchAsync(string repoDirectory, GitAuth? auth, ILogSink log, CancellationToken cancellationToken)
    {
        await RunGitAsync(["fetch", "--progress"], repoDirectory, auth, log, "git fetch", cancellationToken);
    }

    public async Task PullFastForwardAsync(string repoDirectory, GitAuth? auth, ILogSink log, CancellationToken cancellationToken)
    {
        await RunGitAsync(["pull", "--ff-only", "--progress"], repoDirectory, auth, log, "git pull", cancellationToken);
    }

    /// <summary>
    /// Runs with --no-optional-locks: a plain git status takes .git/index.lock to refresh the index, and when
    /// it is killed (a cancelled request) or the folder moves under it, that lock is left behind and blocks
    /// every git command the user runs in the workspace.
    /// </summary>
    public async Task<GitStatus> GetStatusAsync(string repoDirectory, CancellationToken cancellationToken)
    {
        var request = new ProcessRequest("git", ["--no-optional-locks", "status", "--porcelain=v2", "--branch"], repoDirectory);
        var result = await processRunner.RunAsync(request, new StringLogSink(), cancellationToken);

        if (result.ExitCode != 0)
        {
            throw new DevHangarException("Could not read the git status of this workspace.");
        }

        var status = ParseStatus(result.Stdout);
        var lastCommit = await GetLastCommitAsync(repoDirectory, cancellationToken);

        return status with { LastCommit = lastCommit };
    }

    public static GitStatus ParseStatus(string porcelainV2Output)
    {
        string? branch = null;
        var changedFileCount = 0;
        var hasUpstream = false;
        var ahead = 0;
        var behind = 0;

        foreach (var line in porcelainV2Output.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            if (line.StartsWith("# branch.head ", StringComparison.Ordinal))
            {
                var head = line["# branch.head ".Length..];
                branch = head == "(detached)" ? null : head;
            }
            else if (line.StartsWith("# branch.upstream ", StringComparison.Ordinal))
            {
                hasUpstream = true;
            }
            else if (line.StartsWith("# branch.ab ", StringComparison.Ordinal))
            {
                (ahead, behind) = ParseAheadBehind(line["# branch.ab ".Length..]);
            }
            else if (!line.StartsWith('#'))
            {
                changedFileCount++;
            }
        }

        return new GitStatus(branch, changedFileCount, ahead, behind, hasUpstream, LastCommit: null);
    }

    /// <summary>
    /// Reads the output of <see cref="LastCommitFormat"/>. Returns null when there is no commit to describe.
    /// </summary>
    public static GitCommit? ParseLastCommit(string logOutput)
    {
        var fields = logOutput.TrimEnd('\n').Split(FieldSeparator);

        if (fields.Length != 3)
        {
            return null;
        }

        var committedAt = DateTimeOffset.Parse(fields[2], CultureInfo.InvariantCulture);

        return new GitCommit(fields[0], fields[1], committedAt);
    }

    private async Task<GitCommit?> GetLastCommitAsync(string repoDirectory, CancellationToken cancellationToken)
    {
        var request = new ProcessRequest("git", ["--no-optional-locks", "log", "-1", LastCommitFormat], repoDirectory);
        var result = await processRunner.RunAsync(request, new StringLogSink(), cancellationToken);

        // git log fails on a branch with no commits yet, which is not an error for the status.
        if (result.ExitCode != 0)
        {
            return null;
        }

        return ParseLastCommit(result.Stdout);
    }

    private static (int Ahead, int Behind) ParseAheadBehind(string text)
    {
        var parts = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var ahead = int.Parse(parts[0].TrimStart('+'), CultureInfo.InvariantCulture);
        var behind = int.Parse(parts[1].TrimStart('-'), CultureInfo.InvariantCulture);

        return (ahead, behind);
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

    private async Task RunGitAsync(
        IReadOnlyList<string> arguments,
        string? workingDirectory,
        GitAuth? auth,
        ILogSink log,
        string description,
        CancellationToken cancellationToken)
    {
        using var authFiles = GitAuthFiles.Create(options, auth);
        var environment = GitProcessEnvironment.Build(options, auth, authFiles);
        var request = new ProcessRequest("git", arguments, workingDirectory, environment);
        var watcher = new GitAuthFailureWatcher(log);

        var result = await processRunner.RunAsync(request, watcher, cancellationToken);

        if (result.ExitCode != 0)
        {
            throw new DevHangarException(DescribeFailure(description, result.ExitCode, watcher.Failure, auth));
        }
    }

    private static string DescribeFailure(string description, int exitCode, GitAuthFailureKind failure, GitAuth? auth)
    {
        var message = $"{description} failed (exit code {exitCode}).";
        var hint = GitAuthFailure.Hint(failure, auth);

        if (hint is null)
        {
            return message;
        }

        return $"{message} {hint}";
    }
}
