namespace DevHangar.Api.Contracts;

/// <param name="Label">A name for the key. Empty keeps the comment the key came with.</param>
/// <param name="PublicKey">The line from a .pub file.</param>
public record AddSshKeyRequest(string? Label, string PublicKey);
