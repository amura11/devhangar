namespace DevHangar.Core.Domain;

public enum CredentialKind
{
    SshAgent,
    Token,
    SshKey,
}

public class GitCredential
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Label { get; set; } = "";

    public CredentialKind Kind { get; set; }

    public string Host { get; set; } = "";

    public string? Username { get; set; }

    /// <summary>The public half of an SshKey credential, safe to show so it can be added to the git host.</summary>
    public string? PublicKey { get; set; }

    /// <summary>The token or the private SSH key, encrypted with Data Protection. Never sent back to the UI.</summary>
    public string? EncryptedSecret { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
