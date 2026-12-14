namespace DevHangar.Core.Abstractions;

/// <summary>
/// Creates and checks SSH keys, with the OpenSSH tools behind it.
/// </summary>
public interface ISshKeyTool
{
    /// <summary>Makes a new ed25519 key with no passphrase.</summary>
    Task<SshKeyPair> GenerateAsync(string comment, CancellationToken cancellationToken);

    /// <summary>
    /// Works out the public key of a private key. Throws an invalid-input error when the text is not a usable
    /// key, including a key that is protected by a passphrase.
    /// </summary>
    Task<string> DerivePublicKeyAsync(string privateKey, CancellationToken cancellationToken);
}
