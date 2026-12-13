namespace DevHangar.Core.Disk;

public interface IDiskService
{
    Task<IReadOnlyList<DiskUsageEntry>> GetUsageAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Removes unused build cache or untagged images on the Docker host. Returns Docker's summary.
    /// </summary>
    Task<string> PruneAsync(PruneTarget target, CancellationToken cancellationToken);
}
