using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Infrastructure;

/// <summary>
/// Downloads the containers.dev index and caches it on disk for a day. A stale cache is used when the network is down.
/// </summary>
public sealed class HttpCatalogSource(HttpClient httpClient, DevHangarOptions options, TimeProvider timeProvider) : ICatalogSource
{
    public const string IndexUrl = "https://containers.dev/static/devcontainer-index.json";

    private static readonly TimeSpan CacheLifetime = TimeSpan.FromHours(24);

    private string CachePath => Path.Combine(options.DataDir, "cache", "devcontainer-index.json");

    public async Task<string> GetIndexJsonAsync(CancellationToken cancellationToken)
    {
        if (IsCacheFresh())
        {
            return await File.ReadAllTextAsync(CachePath, cancellationToken);
        }

        try
        {
            var json = await httpClient.GetStringAsync(new Uri(IndexUrl), cancellationToken);

            Directory.CreateDirectory(Path.GetDirectoryName(CachePath)!);
            await File.WriteAllTextAsync(CachePath, json, cancellationToken);

            return json;
        }
        catch (HttpRequestException exception)
        {
            if (File.Exists(CachePath))
            {
                return await File.ReadAllTextAsync(CachePath, cancellationToken);
            }

            throw new DevHangarException("Could not download the containers.dev index: " + exception.Message);
        }
    }

    private bool IsCacheFresh()
    {
        if (!File.Exists(CachePath))
        {
            return false;
        }

        var written = new DateTimeOffset(File.GetLastWriteTimeUtc(CachePath), TimeSpan.Zero);

        return timeProvider.GetUtcNow() - written < CacheLifetime;
    }
}
