namespace DevHangar.Core.Ssh;

/// <summary>
/// A key made for the user's computer. The private key is returned once and is not stored.
/// </summary>
public record GeneratedClientKey(AuthorizedKey Key, string PrivateKey);
