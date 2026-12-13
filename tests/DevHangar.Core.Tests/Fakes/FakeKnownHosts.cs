using System.Collections.ObjectModel;
using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Tests.Fakes;

public sealed class FakeKnownHosts : IKnownHosts
{
    public bool Trusted { get; set; }

    public Collection<HostKey> Keys { get; } = [new HostKey("ssh-ed25519", "SHA256:aaa", "host ssh-ed25519 AAAA")];

    public Collection<HostKey> Added { get; } = [];

    public Task<bool> IsTrustedAsync(string host, int port, CancellationToken cancellationToken)
    {
        return Task.FromResult(Trusted);
    }

    public Task<IReadOnlyList<HostKey>> ScanAsync(string host, int port, CancellationToken cancellationToken)
    {
        return Task.FromResult<IReadOnlyList<HostKey>>(Keys.ToList());
    }

    public Task AddAsync(IReadOnlyList<HostKey> keys, CancellationToken cancellationToken)
    {
        foreach (var key in keys)
        {
            Added.Add(key);
        }

        return Task.CompletedTask;
    }
}
