namespace DevHangar.Core.Updates;

/// <param name="UpdateAvailable">Null when it cannot be told, for example for an image built locally.</param>
public record UpdateCheck(DateTimeOffset CheckedAt, bool? UpdateAvailable, string? LatestDigest, string? Error);
