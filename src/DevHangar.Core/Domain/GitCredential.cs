namespace DevHangar.Core.Domain;

public enum CredentialKind
{
    SshAgent,
    Token,
}

public class GitCredential
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Label { get; set; } = "";

    public CredentialKind Kind { get; set; }

    public string Host { get; set; } = "";

    public string? Username { get; set; }

    /// <summary>The token, encrypted with Data Protection. Never sent back to the UI.</summary>
    public string? EncryptedSecret { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
