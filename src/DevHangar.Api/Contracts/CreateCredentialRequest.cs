namespace DevHangar.Api.Contracts;

public record CreateCredentialRequest(string Label, string Host, string? Username, string Token);
