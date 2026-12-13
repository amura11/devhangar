namespace DevHangar.Core.Abstractions;

/// <summary>
/// A config file as it was in one commit, plus the change that commit made.
/// </summary>
public record ConfigVersion(string Sha, string Content, string Diff);
