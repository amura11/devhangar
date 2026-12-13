using System.Text.Json;

namespace DevHangar.Core.Workspaces;

/// <summary>
/// Reads the devcontainer.metadata label the CLI puts on a container: an array that merges the image's and the
/// config's settings. It tells us the remote user and the forwarded ports.
/// </summary>
public record DevcontainerMetadata(string? RemoteUser, IReadOnlyList<int> ForwardedPorts)
{
    public const string LabelName = "devcontainer.metadata";

    public static DevcontainerMetadata Parse(string? label)
    {
        if (string.IsNullOrWhiteSpace(label))
        {
            return new DevcontainerMetadata(null, []);
        }

        try
        {
            using var document = JsonDocument.Parse(label);

            return ParseEntries(document.RootElement);
        }
        catch (JsonException)
        {
            return new DevcontainerMetadata(null, []);
        }
    }

    private static DevcontainerMetadata ParseEntries(JsonElement root)
    {
        var entries = root.ValueKind == JsonValueKind.Array ? root.EnumerateArray().ToList() : [root];
        string? user = null;
        var ports = new List<int>();

        foreach (var entry in entries)
        {
            user = ReadUser(entry) ?? user;
            ports.AddRange(ReadForwardedPorts(entry));
        }

        return new DevcontainerMetadata(user, ports.Distinct().ToList());
    }

    private static string? ReadUser(JsonElement entry)
    {
        if (entry.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        if (entry.TryGetProperty("remoteUser", out var remote) && remote.ValueKind == JsonValueKind.String)
        {
            return remote.GetString();
        }

        if (entry.TryGetProperty("containerUser", out var container) && container.ValueKind == JsonValueKind.String)
        {
            return container.GetString();
        }

        return null;
    }

    private static IEnumerable<int> ReadForwardedPorts(JsonElement entry)
    {
        if (entry.ValueKind != JsonValueKind.Object || !entry.TryGetProperty("forwardPorts", out var forwarded))
        {
            return [];
        }

        if (forwarded.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        return forwarded.EnumerateArray().Where(item => item.ValueKind == JsonValueKind.Number).Select(item => item.GetInt32());
    }
}
