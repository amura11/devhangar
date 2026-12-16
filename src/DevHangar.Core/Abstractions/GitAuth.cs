namespace DevHangar.Core.Abstractions;

/// <summary>
/// What git needs to authenticate: a username and token for HTTPS, or a private key for SSH.
/// </summary>
public record GitAuth(string Username, string Token, string? SshPrivateKey = null);
