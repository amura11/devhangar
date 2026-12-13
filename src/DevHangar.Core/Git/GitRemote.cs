using System.Globalization;
using System.Text.RegularExpressions;

namespace DevHangar.Core.Git;

public static partial class GitRemote
{
    private const int DefaultSshPort = 22;

    /// <summary>
    /// Finds the SSH host of a remote such as git@github.com:owner/repo.git or ssh://git@host:2222/owner/repo.
    /// Returns false for HTTPS and local paths.
    /// </summary>
    public static bool TryGetSshEndpoint(string repoUrl, out string host, out int port)
    {
        host = "";
        port = DefaultSshPort;

        if (repoUrl.StartsWith("ssh://", StringComparison.OrdinalIgnoreCase))
        {
            return TryParseSshUrl(repoUrl, out host, out port);
        }

        var scpLike = ScpLike().Match(repoUrl);

        if (!scpLike.Success)
        {
            return false;
        }

        host = scpLike.Groups["host"].Value;

        return true;
    }

    public static bool IsHttp(string repoUrl)
    {
        return repoUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            || repoUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase);
    }

    private static bool TryParseSshUrl(string repoUrl, out string host, out int port)
    {
        host = "";
        port = DefaultSshPort;

        var parsed = Uri.TryCreate(repoUrl, UriKind.Absolute, out var uri);

        if (!parsed || string.IsNullOrEmpty(uri!.Host))
        {
            return false;
        }

        host = uri.Host;
        port = uri.IsDefaultPort ? DefaultSshPort : uri.Port;

        return true;
    }

    // user@host:path, where the path does not start with a slash-less drive or scheme.
    [GeneratedRegex(@"^(?:[\w.\-]+@)?(?<host>[\w.\-]+):(?!//)(?<path>.+)$")]
    private static partial Regex ScpLike();
}
