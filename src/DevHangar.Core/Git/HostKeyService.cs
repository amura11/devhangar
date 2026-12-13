using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Git;

public sealed class HostKeyService(IKnownHosts knownHosts) : IHostKeyService
{
    public async Task<HostKeyCheck> CheckAsync(string repoUrl, CancellationToken cancellationToken)
    {
        if (!GitRemote.TryGetSshEndpoint(repoUrl, out var host, out var port))
        {
            return new HostKeyCheck(null, 0, UsesSsh: false, IsTrusted: true, []);
        }

        if (await knownHosts.IsTrustedAsync(host, port, cancellationToken))
        {
            return new HostKeyCheck(host, port, UsesSsh: true, IsTrusted: true, []);
        }

        var keys = await knownHosts.ScanAsync(host, port, cancellationToken);

        return new HostKeyCheck(host, port, UsesSsh: true, IsTrusted: false, keys);
    }

    public async Task TrustAsync(string repoUrl, IReadOnlyList<string> confirmedFingerprints, CancellationToken cancellationToken)
    {
        if (!GitRemote.TryGetSshEndpoint(repoUrl, out var host, out var port))
        {
            throw DevHangarException.Invalid("This remote does not use SSH.");
        }

        var keys = await knownHosts.ScanAsync(host, port, cancellationToken);
        var scanned = keys.Select(key => key.Fingerprint).OrderBy(fingerprint => fingerprint, StringComparer.Ordinal);
        var confirmed = confirmedFingerprints.OrderBy(fingerprint => fingerprint, StringComparer.Ordinal);

        if (!scanned.SequenceEqual(confirmed))
        {
            throw DevHangarException.Conflict($"The host keys of {host} changed since you reviewed them. Check the fingerprints again.");
        }

        await knownHosts.AddAsync(keys, cancellationToken);
    }
}
