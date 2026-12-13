namespace DevHangar.Core.Updates;

/// <summary>
/// The Docker side of updating DevHangar itself.
/// </summary>
public interface ISelfUpdateHost
{
    /// <summary>
    /// The container DevHangar is running in, or null when it is not running in one (a dev machine).
    /// </summary>
    Task<SelfContainer?> FindSelfAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Saves the configuration baked into the running image, so the updater can still tell the user's settings from the
    /// image's defaults after Docker forgets the image (see the updater's IBakedConfigStore). Does nothing when the image
    /// can no longer be inspected or a copy already exists.
    /// </summary>
    Task SaveImageSnapshotAsync(string directory, CancellationToken cancellationToken);

    Task PullAsync(ImageReference image, CancellationToken cancellationToken);

    Task<bool> IsUpdaterRunningAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Starts the updater helper, which removes itself when done, and returns once it is running.
    /// </summary>
    Task StartUpdaterAsync(UpdaterLaunch launch, CancellationToken cancellationToken);
}
