using System.Text.RegularExpressions;

namespace DevHangar.Core.Workspaces;

/// <summary>
/// The name of the folder the repo is cloned into, under the workspace directory (design §5.3).
/// The devcontainer CLI mounts it at /workspaces/&lt;name&gt; by default, so tools that key on the path
/// (such as Claude Code's per-project history) can tell workspaces apart.
/// </summary>
public static partial class RepoFolderName
{
    /// <summary>The folder used before names were derived from the repo; existing workspaces keep it.</summary>
    public const string Legacy = "repo";

    private const int MaxLength = 100;

    /// <summary>
    /// Names DevHangar keeps, or may keep later, next to the clone in the workspace directory.
    /// Compared case-insensitively so a case-insensitive host filesystem cannot collide either.
    /// </summary>
    private static readonly HashSet<string> Reserved = new(StringComparer.OrdinalIgnoreCase)
    {
        "ops",
        "logs",
        "tmp",
        "cache",
        "config",
        "state",
    };

    /// <summary>
    /// Turns "git@github.com:owner/my-app.git" into "my-app".
    /// </summary>
    public static string FromRepoUrl(string repoUrl)
    {
        var trimmed = repoUrl.Trim().TrimEnd('/');

        if (trimmed.EndsWith(".git", StringComparison.OrdinalIgnoreCase))
        {
            trimmed = trimmed[..^4];
        }

        var parts = trimmed.Split(['/', ':'], StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length == 0)
        {
            return Legacy;
        }

        var name = Sanitize(parts[^1]);

        if (name.Length == 0)
        {
            return Legacy;
        }

        if (IsReserved(name))
        {
            return $"{name}-repo";
        }

        return name;
    }

    /// <summary>
    /// Checks a name the user asked for. Unlike <see cref="FromRepoUrl"/> it never rewrites the name,
    /// so the folder is exactly what was typed or the request fails.
    /// </summary>
    public static string Validate(string requested)
    {
        var name = requested.Trim();

        if (!ValidName().IsMatch(name))
        {
            throw DevHangarException.Invalid(
                $"The repo folder name must be 1 to {MaxLength} letters, digits, '.', '_' or '-', and start with a letter or digit.");
        }

        if (IsReserved(name))
        {
            throw DevHangarException.Invalid($"'{name}' is reserved for DevHangar's own files. Choose another repo folder name.");
        }

        return name;
    }

    public static bool IsReserved(string name)
    {
        return Reserved.Contains(name);
    }

    private static string Sanitize(string input)
    {
        var replaced = InvalidCharacters().Replace(input, "-");
        var collapsed = RepeatedDashes().Replace(replaced, "-");
        var name = LeadingNonAlphanumerics().Replace(collapsed, "");

        if (name.Length > MaxLength)
        {
            name = name[..MaxLength];
        }

        return name.TrimEnd('-');
    }

    [GeneratedRegex("^[A-Za-z0-9][A-Za-z0-9._-]{0,99}$")]
    private static partial Regex ValidName();

    [GeneratedRegex("[^A-Za-z0-9._-]+")]
    private static partial Regex InvalidCharacters();

    [GeneratedRegex("-{2,}")]
    private static partial Regex RepeatedDashes();

    [GeneratedRegex("^[^A-Za-z0-9]+")]
    private static partial Regex LeadingNonAlphanumerics();
}
