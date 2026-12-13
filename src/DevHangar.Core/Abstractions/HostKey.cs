namespace DevHangar.Core.Abstractions;

/// <param name="KeyType">For example ssh-ed25519.</param>
/// <param name="Fingerprint">For example SHA256:abc….</param>
/// <param name="Line">The known_hosts line to store if the user trusts this key.</param>
public record HostKey(string KeyType, string Fingerprint, string Line);
