namespace DevHangar.Core.Updates;

public interface IUpdateService
{
    Task<UpdateStatus> GetStatusAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Asks the registry whether a newer image exists for the tag DevHangar is running.
    /// </summary>
    Task<UpdateStatus> CheckAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Backs up the database, then starts the updater helper. DevHangar is replaced a moment later and comes back on the new image.
    /// </summary>
    Task StartUpdateAsync(CancellationToken cancellationToken);

    Task<UpdateSettings> GetSettingsAsync(CancellationToken cancellationToken);

    Task<UpdateSettings> SaveSettingsAsync(UpdateSettings desired, CancellationToken cancellationToken);
}
