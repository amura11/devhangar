namespace DevHangar.Core.Abstractions;

/// <summary>
/// A username and token for HTTPS git operations.
/// </summary>
public record GitAuth(string Username, string Token);
