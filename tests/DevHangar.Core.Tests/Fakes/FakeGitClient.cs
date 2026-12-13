using System.Collections.ObjectModel;
using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Tests.Fakes;

public sealed class FakeGitClient : IGitClient
{
    public Collection<string> ClonedUrls { get; } = [];

    public Task CloneAsync(string repoUrl, string? branch, string destinationDirectory, ILogSink log, CancellationToken cancellationToken)
    {
        ClonedUrls.Add(repoUrl);

        return Task.CompletedTask;
    }
}
