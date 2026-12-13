using System.Text.Json;
using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Workspaces;

public static class ConfigValidator
{
    private static readonly JsonDocumentOptions JsoncOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    /// <summary>
    /// Checks the syntax here first, because `devcontainer read-configuration` accepts truncated JSON.
    /// Then asks the CLI, which catches problems the syntax check cannot.
    /// </summary>
    public static async Task EnsureValidAsync(IDevcontainerCli devcontainer, string? content, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            throw DevHangarException.Invalid("The config is empty.");
        }

        EnsureWellFormed(content);

        var validation = await devcontainer.ValidateConfigAsync(content, cancellationToken);

        if (!validation.IsValid)
        {
            throw DevHangarException.Invalid($"Invalid devcontainer config: {validation.Message}");
        }
    }

    public static void EnsureWellFormed(string content)
    {
        try
        {
            using var document = JsonDocument.Parse(content, JsoncOptions);

            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                throw DevHangarException.Invalid("A devcontainer config must be a JSON object.");
            }
        }
        catch (JsonException exception)
        {
            var line = (exception.LineNumber ?? 0) + 1;
            var column = (exception.BytePositionInLine ?? 0) + 1;

            throw DevHangarException.Invalid($"Invalid JSON at line {line}, column {column}: {exception.Message}");
        }
    }
}
