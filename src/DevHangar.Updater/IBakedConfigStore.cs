using Docker.DotNet.Models;

namespace DevHangar.Updater;

/// <summary>
/// The configuration baked into an image (its environment, labels, command and so on), saved by DevHangar while the
/// image could still be inspected. Docker's containerd image store forgets an image once its tag moves on, even though
/// a container still runs from it, and without this the updater could not tell the user's settings from the image's.
/// </summary>
public interface IBakedConfigStore
{
    Task<Config?> LoadAsync(string imageId, CancellationToken cancellationToken);
}
