using System.Text.RegularExpressions;

namespace DevHangar.Core.Updates;

/// <summary>
/// Works out which container this process is running in.
/// </summary>
public static partial class SelfContainerId
{
    /// <summary>
    /// Docker bind-mounts /etc/hostname and friends from /var/lib/docker/containers/&lt;id&gt;/, which shows up in mountinfo.
    /// The hostname is the short id unless the container sets its own, so it is only the fallback.
    /// </summary>
    public static string? Detect(IEnumerable<string> mountInfoLines, string? hostname)
    {
        foreach (var line in mountInfoLines)
        {
            var match = ContainerDirectory().Match(line);

            if (match.Success)
            {
                return match.Groups["id"].Value;
            }
        }

        return string.IsNullOrWhiteSpace(hostname) ? null : hostname;
    }

    [GeneratedRegex("/containers/(?<id>[0-9a-f]{64})/", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex ContainerDirectory();
}
