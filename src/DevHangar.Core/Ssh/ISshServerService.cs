namespace DevHangar.Core.Ssh;

public interface ISshServerService
{
    Task<SshServerInfo> GetInfoAsync(CancellationToken cancellationToken);

    Task<AuthorizedKey> AddKeyAsync(string label, string publicKey, CancellationToken cancellationToken);

    /// <summary>Makes a key pair, authorizes the public key and hands back the private key once.</summary>
    Task<GeneratedClientKey> GenerateKeyAsync(string label, CancellationToken cancellationToken);

    Task RemoveKeyAsync(string id, CancellationToken cancellationToken);
}
