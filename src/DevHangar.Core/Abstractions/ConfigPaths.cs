namespace DevHangar.Core.Abstractions;

/// <summary>
/// Locations inside the Config Store repository (design §5.3).
/// </summary>
public static class ConfigPaths
{
    public const string FileName = "devcontainer.json";

    public static string ForWorkspace(string slug)
    {
        return $"workspaces/{slug}";
    }

    public static string ForTemplate(string slug)
    {
        return $"templates/{slug}";
    }
}
