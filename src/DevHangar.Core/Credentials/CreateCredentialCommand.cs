namespace DevHangar.Core.Credentials;

public record CreateCredentialCommand(string Label, string Host, string? Username, string Token);
