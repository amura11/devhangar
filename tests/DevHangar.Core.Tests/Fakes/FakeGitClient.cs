using System.Collections.ObjectModel;
using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Tests.Fakes;

public sealed class FakeGitClient : IGitClient
{
    public Collection<string> ClonedUrls { get; } = [];

    public Collection<GitAuth?> AuthUsed { get; } = [];

    public int Pulls { get; private set; }

    public int Fetches { get; private set; }

    public GitStatus Status { get; set; } = new("main", 0, 0, 0, true, null);

    public Task CloneAsync(
        string repoUrl,
        string? branch,
        string destinationDirectory,
        GitAuth? auth,
        ILogSink log,
        CancellationToken cancellationToken)
    {
        ClonedUrls.Add(repoUrl);
        AuthUsed.Add(auth);

        return Task.CompletedTask;
    }

    public Task FetchAsync(string repoDirectory, GitAuth? auth, ILogSink log, CancellationToken cancellationToken)
    {
        Fetches++;

        return Task.CompletedTask;
    }

    public Task PullFastForwardAsync(string repoDirectory, GitAuth? auth, ILogSink log, CancellationToken cancellationToken)
    {
        Pulls++;
        AuthUsed.Add(auth);

        return Task.CompletedTask;
    }

    public Task<GitStatus> GetStatusAsync(string repoDirectory, CancellationToken cancellationToken)
    {
        return Task.FromResult(Status);
    }
}
