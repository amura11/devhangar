using DevHangar.Core.Git;

namespace DevHangar.Core.Tests.Fakes;

public sealed class FakeHostKeyService : IHostKeyService
{
    public bool UsesSsh { get; set; }

    public bool Trusted { get; set; } = true;

    public Task<HostKeyCheck> CheckAsync(string repoUrl, CancellationToken cancellationToken)
    {
        return Task.FromResult(new HostKeyCheck("example.com", 22, UsesSsh, Trusted, []));
    }

    public Task TrustAsync(string repoUrl, IReadOnlyList<string> confirmedFingerprints, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
