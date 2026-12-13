namespace DevHangar.Core.Abstractions;

/// <summary>
/// The SSH known_hosts file kept in the data directory, with trust on first use (design §7.1).
/// </summary>
public interface IKnownHosts
{
    Task<bool> IsTrustedAsync(string host, int port, CancellationToken cancellationToken);

    /// <summary>
    /// Asks the server for its host keys. Nothing is stored.
    /// </summary>
    Task<IReadOnlyList<HostKey>> ScanAsync(string host, int port, CancellationToken cancellationToken);

    Task AddAsync(IReadOnlyList<HostKey> keys, CancellationToken cancellationToken);
}
