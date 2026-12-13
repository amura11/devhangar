using System.Text.RegularExpressions;

namespace DevHangar.Core.Workspaces;

public static partial class SlugGenerator
{
    private const int MaxLength = 60;

    /// <summary>
    /// Turns "git@github.com:owner/repo.git" into "owner-repo".
    /// </summary>
    public static string FromRepoUrl(string repoUrl)
    {
        var trimmed = repoUrl.Trim().TrimEnd('/');

        if (trimmed.EndsWith(".git", StringComparison.OrdinalIgnoreCase))
        {
            trimmed = trimmed[..^4];
        }

        var parts = trimmed.Split(['/', ':'], StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length < 2)
        {
            return Normalize(trimmed);
        }

        var owner = parts[^2];
        var repo = parts[^1];

        return Normalize($"{owner}-{repo}");
    }

    public static string Normalize(string input)
    {
        var lowered = input.ToLowerInvariant();
        var dashed = NonSlugCharacters().Replace(lowered, "-");
        var collapsed = RepeatedDashes().Replace(dashed, "-");
        var slug = collapsed.Trim('-');

        if (slug.Length > MaxLength)
        {
            slug = slug[..MaxLength].Trim('-');
        }

        return slug.Length == 0 ? "workspace" : slug;
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonSlugCharacters();

    [GeneratedRegex("-{2,}")]
    private static partial Regex RepeatedDashes();
}
