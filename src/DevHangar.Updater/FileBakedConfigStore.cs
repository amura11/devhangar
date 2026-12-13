using Docker.DotNet.Models;
using Newtonsoft.Json;

namespace DevHangar.Updater;

public sealed class FileBakedConfigStore(string? directory) : IBakedConfigStore
{
    public async Task<Config?> LoadAsync(string imageId, CancellationToken cancellationToken)
    {
        if (directory is null)
        {
            return null;
        }

        var path = Path.Combine(directory, $"baked-{imageId.Replace("sha256:", "", StringComparison.Ordinal)}.json");

        if (!File.Exists(path))
        {
            return null;
        }

        var json = await File.ReadAllTextAsync(path, cancellationToken);

        return JsonConvert.DeserializeObject<Config>(json);
    }
}
