namespace DevHangar.Core.Abstractions;

public record GitCommit(string Sha, string Subject, DateTimeOffset CommittedAt);
