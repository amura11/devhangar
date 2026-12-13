namespace DevHangar.Core.Git;

public interface IHostKeyService
{
    /// <summary>
    /// Reports whether the remote's SSH host is trusted yet. When it is not, the result carries the fingerprints to show the user.
    /// </summary>
    Task<HostKeyCheck> CheckAsync(string repoUrl, CancellationToken cancellationToken);

    /// <summary>
    /// Trusts the host after the user confirmed the fingerprints. The host is scanned again and the keys must still match,
    /// so a key swapped in between is refused.
    /// </summary>
    Task TrustAsync(string repoUrl, IReadOnlyList<string> confirmedFingerprints, CancellationToken cancellationToken);
}
