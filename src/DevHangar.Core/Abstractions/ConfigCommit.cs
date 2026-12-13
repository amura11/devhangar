namespace DevHangar.Core.Abstractions;

public record ConfigCommit(string Sha, string Message, DateTimeOffset CommittedAt);
