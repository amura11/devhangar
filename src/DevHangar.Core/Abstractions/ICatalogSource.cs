namespace DevHangar.Core.Abstractions;

/// <summary>
/// The containers.dev index of published Features and Templates, as JSON text. Implementations cache it.
/// </summary>
public interface ICatalogSource
{
    Task<string> GetIndexJsonAsync(CancellationToken cancellationToken);
}
