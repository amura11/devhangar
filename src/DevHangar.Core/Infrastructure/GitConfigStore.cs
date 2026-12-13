using System.Globalization;
using System.Text.RegularExpressions;
using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Infrastructure;

public sealed partial class GitConfigStore(IProcessRunner processRunner, DevHangarOptions options) : IConfigStore, IDisposable
{
    private const char FieldSeparator = '\u001f';

    private readonly SemaphoreSlim _gate = new(1, 1);

    private string Root => Path.Combine(options.DataDir, "configs");

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);

        try
        {
            Directory.CreateDirectory(Root);

            if (!Directory.Exists(Path.Combine(Root, ".git")))
            {
                await RunGitAsync(["init", "-q", "-b", "main"], cancellationToken);
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    public string GetDirectoryPath(string directory)
    {
        return ResolveDirectory(directory);
    }

    public async Task<string?> ReadAsync(string directory, CancellationToken cancellationToken)
    {
        var path = Path.Combine(ResolveDirectory(directory), ConfigPaths.FileName);

        if (!File.Exists(path))
        {
            return null;
        }

        return await File.ReadAllTextAsync(path, cancellationToken);
    }

    public async Task<bool> SaveAsync(string directory, string content, string message, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);

        try
        {
            var fullDirectory = ResolveDirectory(directory);
            Directory.CreateDirectory(fullDirectory);

            var path = Path.Combine(fullDirectory, ConfigPaths.FileName);
            await File.WriteAllTextAsync(path, EnsureTrailingNewline(content), cancellationToken);

            return await CommitDirectoryAsync(directory, message, cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task CopyAsync(string fromDirectory, string toDirectory, string message, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);

        try
        {
            var source = ResolveDirectory(fromDirectory);
            var target = ResolveDirectory(toDirectory);

            if (Directory.Exists(target))
            {
                Directory.Delete(target, recursive: true);
            }

            CopyDirectory(source, target);

            await CommitDirectoryAsync(toDirectory, message, cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task ImportDirectoryAsync(string sourceDirectory, string toDirectory, string message, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);

        try
        {
            var target = ResolveDirectory(toDirectory);

            if (Directory.Exists(target))
            {
                Directory.Delete(target, recursive: true);
            }

            CopyDirectory(sourceDirectory, target);

            await CommitDirectoryAsync(toDirectory, message, cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task SetRemoteAsync(string? remoteUrl, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);

        try
        {
            var existing = await TryRunGitAsync(["remote", "get-url", "origin"], cancellationToken);
            var hasRemote = existing.ExitCode == 0;

            if (remoteUrl is null)
            {
                if (hasRemote)
                {
                    await RunGitAsync(["remote", "remove", "origin"], cancellationToken);
                }

                return;
            }

            var verb = hasRemote ? "set-url" : "add";

            await RunGitAsync(["remote", verb, "origin", "--", remoteUrl], cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<bool> PushAsync(GitAuth? auth, ILogSink log, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);

        try
        {
            var remote = await TryRunGitAsync(["remote", "get-url", "origin"], cancellationToken);

            if (remote.ExitCode != 0)
            {
                return false;
            }

            using var askPass = auth is null ? null : AskPassScript.Create(Path.Combine(options.DataDir, "tmp"));
            var environment = GitProcessEnvironment.Build(options, auth, askPass);
            var result = await RunAsync(["push", "-u", "origin", "main"], log, cancellationToken, environment);

            if (result.ExitCode != 0)
            {
                throw new DevHangarException($"git push failed (exit code {result.ExitCode}).");
            }

            return true;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task DeleteAsync(string directory, string message, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);

        try
        {
            var fullDirectory = ResolveDirectory(directory);

            if (!Directory.Exists(fullDirectory))
            {
                // A workspace that only ever used the repo's own config never had a directory here.
                return;
            }

            Directory.Delete(fullDirectory, recursive: true);

            await CommitDirectoryAsync(directory, message, cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<IReadOnlyList<ConfigCommit>> GetHistoryAsync(string directory, CancellationToken cancellationToken)
    {
        ResolveDirectory(directory);

        var format = $"--format=%H{FieldSeparator}%aI{FieldSeparator}%s";
        var result = await TryRunGitAsync(["log", format, "--", directory], cancellationToken);

        // A repository with no commits yet has no history.
        if (result.ExitCode != 0)
        {
            return [];
        }

        var lines = result.Stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries);

        return lines.Select(ParseCommit).ToList();
    }

    public async Task<ConfigVersion> GetVersionAsync(string directory, string sha, CancellationToken cancellationToken)
    {
        ResolveDirectory(directory);
        ValidateSha(sha);

        var content = await TryRunGitAsync(["show", $"{sha}:{directory}/{ConfigPaths.FileName}"], cancellationToken);
        var diff = await RunGitAsync(["show", "--format=", sha, "--", directory], cancellationToken);

        return new ConfigVersion(sha, content.ExitCode == 0 ? content.Stdout : "", diff);
    }

    public async Task RestoreAsync(string directory, string sha, string message, CancellationToken cancellationToken)
    {
        ResolveDirectory(directory);
        ValidateSha(sha);

        await _gate.WaitAsync(cancellationToken);

        try
        {
            var fullDirectory = ResolveDirectory(directory);

            if (Directory.Exists(fullDirectory))
            {
                Directory.Delete(fullDirectory, recursive: true);
            }

            var checkout = await TryRunGitAsync(["checkout", sha, "--", directory], cancellationToken);

            if (checkout.ExitCode != 0)
            {
                throw DevHangarException.NotFound("That version has no files to restore.");
            }

            await CommitDirectoryAsync(directory, message, cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Dispose()
    {
        _gate.Dispose();
    }

    private async Task<bool> CommitDirectoryAsync(string directory, string message, CancellationToken cancellationToken)
    {
        await RunGitAsync(["add", "-A", "--", directory], cancellationToken);

        var staged = await TryRunGitAsync(["diff", "--cached", "--quiet", "--", directory], cancellationToken);
        var hasChanges = staged.ExitCode != 0;

        if (!hasChanges)
        {
            return false;
        }

        await RunGitAsync(["commit", "-q", "-m", message, "--", directory], cancellationToken);

        return true;
    }

    private string ResolveDirectory(string directory)
    {
        var full = Path.GetFullPath(Path.Combine(Root, directory));
        var rootWithSeparator = Path.GetFullPath(Root) + Path.DirectorySeparatorChar;

        if (!full.StartsWith(rootWithSeparator, StringComparison.Ordinal))
        {
            throw DevHangarException.Invalid("Invalid config directory.");
        }

        return full;
    }

    private static void ValidateSha(string sha)
    {
        if (!ShaPattern().IsMatch(sha))
        {
            throw DevHangarException.Invalid("Invalid version id.");
        }
    }

    private static ConfigCommit ParseCommit(string line)
    {
        var parts = line.Split(FieldSeparator);
        var committedAt = DateTimeOffset.Parse(parts[1], CultureInfo.InvariantCulture);

        return new ConfigCommit(parts[0], parts[2], committedAt);
    }

    private static string EnsureTrailingNewline(string content)
    {
        return content.EndsWith('\n') ? content : content + "\n";
    }

    private static void CopyDirectory(string source, string target)
    {
        Directory.CreateDirectory(target);

        foreach (var file in Directory.GetFiles(source))
        {
            var destination = Path.Combine(target, Path.GetFileName(file));
            File.Copy(file, destination, overwrite: true);
        }

        foreach (var subdirectory in Directory.GetDirectories(source))
        {
            var destination = Path.Combine(target, Path.GetFileName(subdirectory));
            CopyDirectory(subdirectory, destination);
        }
    }

    private async Task<string> RunGitAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        var sink = new StringLogSink();
        var result = await RunAsync(arguments, sink, cancellationToken);

        if (result.ExitCode != 0)
        {
            throw new DevHangarException($"Config Store git command failed: {sink}");
        }

        return result.Stdout;
    }

    private Task<ProcessResult> TryRunGitAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        return RunAsync(arguments, new StringLogSink(), cancellationToken);
    }

    private Task<ProcessResult> RunAsync(
        IReadOnlyList<string> arguments,
        ILogSink sink,
        CancellationToken cancellationToken,
        IReadOnlyDictionary<string, string>? environment = null)
    {
        List<string> full =
        [
            "-C", Root,
            "-c", "user.name=DevHangar",
            "-c", "user.email=devhangar@localhost",
            "-c", "commit.gpgsign=false",
            .. arguments,
        ];

        return processRunner.RunAsync(new ProcessRequest("git", full, Environment: environment), sink, cancellationToken);
    }

    [GeneratedRegex("^[0-9a-f]{7,40}$")]
    private static partial Regex ShaPattern();
}
