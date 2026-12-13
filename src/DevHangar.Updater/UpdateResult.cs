using System.Text.Json;
using System.Text.Json.Serialization;

namespace DevHangar.Updater;

public record UpdateResult(UpdateState State, string Image, string? PreviousImageId, string? NewImageId, string Message, DateTimeOffset FinishedAt)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>
    /// Writes through a temporary file so a reader never sees half a document.
    /// </summary>
    public async Task WriteAsync(string path, CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(path);

        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var temporary = $"{path}.tmp";
        var json = JsonSerializer.Serialize(this, JsonOptions);

        await File.WriteAllTextAsync(temporary, json, cancellationToken);
        File.Move(temporary, path, overwrite: true);
    }
}
