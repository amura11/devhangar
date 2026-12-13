namespace DevHangar.Core.Disk;

/// <summary>
/// One row of `docker system df`. Sizes are shown as Docker formats them, for example "1.2GB".
/// </summary>
public record DiskUsageEntry(string Type, string TotalCount, string Active, string Size, string Reclaimable);
