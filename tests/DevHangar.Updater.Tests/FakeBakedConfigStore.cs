using Docker.DotNet.Models;

namespace DevHangar.Updater.Tests;

public sealed class FakeBakedConfigStore : IBakedConfigStore
{
    public Config? Config { get; set; }

    public Task<Config?> LoadAsync(string imageId, CancellationToken cancellationToken)
    {
        return Task.FromResult(Config);
    }
}
