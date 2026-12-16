namespace DevHangar.Core.Ssh;

/// <param name="Id">A short stable id taken from the key itself, safe to use in a URL.</param>
/// <param name="Type">For example ssh-ed25519.</param>
/// <param name="Fingerprint">In the form OpenSSH prints, SHA256:...</param>
/// <param name="Label">The comment of the key line; it is what the user named the key.</param>
public record AuthorizedKey(string Id, string Type, string Fingerprint, string Label, string Line);
