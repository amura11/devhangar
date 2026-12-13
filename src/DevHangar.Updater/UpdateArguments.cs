namespace DevHangar.Updater;

/// <param name="Container">Name or id of the container to replace.</param>
/// <param name="Image">The image to run instead. Null keeps the container's current image reference, which a pull moves forward.</param>
/// <param name="ResultFile">Where to write the outcome as JSON, so the new instance can show it.</param>
/// <param name="BakedDirectory">Where DevHangar saved the running image's configuration, for when Docker no longer has the image.</param>
/// <param name="HealthTimeout">How long the new container has to become healthy before the update is rolled back.</param>
public record UpdateArguments(string Container, string? Image, string? ResultFile, string? BakedDirectory, TimeSpan HealthTimeout)
{
    public static readonly TimeSpan DefaultHealthTimeout = TimeSpan.FromMinutes(2);

    public static UpdateArguments Parse(IReadOnlyList<string> args)
    {
        string? container = null;
        string? image = null;
        string? resultFile = null;
        string? bakedDirectory = null;
        var timeout = DefaultHealthTimeout;

        for (var index = 0; index < args.Count; index++)
        {
            var name = args[index];
            var value = index + 1 < args.Count ? args[index + 1] : null;

            switch (name)
            {
                case "--container":
                    container = value;
                    break;
                case "--image":
                    image = value;
                    break;
                case "--result":
                    resultFile = value;
                    break;
                case "--baked-dir":
                    bakedDirectory = value;
                    break;
                case "--health-timeout":
                    timeout = ParseSeconds(value);
                    break;
                default:
                    throw new ArgumentException($"Unknown argument '{name}'.");
            }

            index++;
        }

        if (string.IsNullOrWhiteSpace(container))
        {
            throw new ArgumentException("--container is required.");
        }

        return new UpdateArguments(container, image, resultFile, bakedDirectory, timeout);
    }

    private static TimeSpan ParseSeconds(string? value)
    {
        if (!int.TryParse(value, out var seconds) || seconds < 1)
        {
            throw new ArgumentException("--health-timeout must be a number of seconds, 1 or more.");
        }

        return TimeSpan.FromSeconds(seconds);
    }
}
