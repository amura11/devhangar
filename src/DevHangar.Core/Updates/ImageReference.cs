namespace DevHangar.Core.Updates;

/// <summary>
/// A container image name split into registry, repository and tag, for asking a registry what a tag points to.
/// </summary>
public record ImageReference(string Registry, string Repository, string Tag)
{
    public const string DockerHub = "docker.io";

    private const string DefaultTag = "latest";
    private const string OfficialNamespace = "library/";

    public static ImageReference? Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Contains('@', StringComparison.Ordinal))
        {
            return null;
        }

        var (name, tag) = SplitTag(text.Trim());
        var (registry, repository) = SplitRegistry(name);

        if (registry == DockerHub && !repository.Contains('/', StringComparison.Ordinal))
        {
            repository = OfficialNamespace + repository;
        }

        return new ImageReference(registry, repository, tag);
    }

    /// <summary>
    /// The same registry and tag with a suffix on the repository name, such as devhangar to devhangar-updater.
    /// </summary>
    public ImageReference WithRepositorySuffix(string suffix)
    {
        return this with { Repository = Repository + suffix };
    }

    /// <summary>
    /// The name Docker expects, always with the registry spelled out.
    /// </summary>
    public override string ToString()
    {
        return $"{Registry}/{Repository}:{Tag}";
    }

    private static (string Name, string Tag) SplitTag(string text)
    {
        var lastSlash = text.LastIndexOf('/');
        var lastColon = text.LastIndexOf(':');

        if (lastColon > lastSlash)
        {
            return (text[..lastColon], text[(lastColon + 1)..]);
        }

        return (text, DefaultTag);
    }

    private static (string Registry, string Repository) SplitRegistry(string name)
    {
        var firstSlash = name.IndexOf('/', StringComparison.Ordinal);

        if (firstSlash < 0)
        {
            return (DockerHub, name);
        }

        var first = name[..firstSlash];
        var looksLikeHost = first.Contains('.', StringComparison.Ordinal) || first.Contains(':', StringComparison.Ordinal) || first == "localhost";

        return looksLikeHost ? (first, name[(firstSlash + 1)..]) : (DockerHub, name);
    }
}
