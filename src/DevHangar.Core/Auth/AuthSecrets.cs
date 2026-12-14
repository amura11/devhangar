namespace DevHangar.Core.Auth;

/// <summary>
/// Secrets that live only in memory: the one-time setup token for a fresh install.
/// </summary>
public sealed class AuthSecrets
{
    public string? SetupToken { get; set; }
}
