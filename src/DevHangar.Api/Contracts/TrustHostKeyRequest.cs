namespace DevHangar.Api.Contracts;

public record TrustHostKeyRequest(string RepoUrl, IReadOnlyList<string> Fingerprints);
