using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Git;

/// <param name="UsesSsh">False for HTTPS and local remotes, which need no host key.</param>
public record HostKeyCheck(string? Host, int Port, bool UsesSsh, bool IsTrusted, IReadOnlyList<HostKey> Keys);
