namespace DevHangar.Core.Updates;

public interface IRegistryClient
{
    /// <summary>
    /// The digest the registry currently serves for the tag, or null when the registry does not say.
    /// </summary>
    Task<string?> GetDigestAsync(ImageReference image, CancellationToken cancellationToken);
}
