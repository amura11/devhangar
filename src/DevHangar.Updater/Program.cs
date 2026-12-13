using DevHangar.Updater;

// Runs as a short-lived helper container started by DevHangar. It replaces DevHangar's own container with one from a
// newer image, which DevHangar cannot do itself because it would stop the very process doing the work.
UpdateArguments arguments;

try
{
    arguments = UpdateArguments.Parse(args);
}
catch (ArgumentException exception)
{
    await Console.Error.WriteLineAsync(exception.Message);
    await Console.Error.WriteLineAsync("Usage: devhangar-updater --container <name|id> [--image <ref>] [--result <file>] [--baked-dir <dir>] [--health-timeout <seconds>]");

    return 2;
}

var dockerHost = Environment.GetEnvironmentVariable("DOCKER_HOST") ?? "unix:///var/run/docker.sock";
using var docker = new DockerHost(new Uri(dockerHost), TimeProvider.System);

await using var logFile = OpenLogFile(arguments.ResultFile);
using var tee = new TeeTextWriter(Console.Out, logFile ?? TextWriter.Null);
var runner = new UpdateRunner(docker, new FileBakedConfigStore(arguments.BakedDirectory), tee, TimeProvider.System);

UpdateResult result;

try
{
    result = await runner.RunAsync(arguments, CancellationToken.None);
}
#pragma warning disable CA1031 // The helper must always report an outcome, whatever went wrong.
catch (Exception exception)
#pragma warning restore CA1031
{
    result = new UpdateResult(UpdateState.Failed, arguments.Image ?? "", null, null, exception.Message, TimeProvider.System.GetUtcNow());
    await Console.Error.WriteLineAsync(exception.Message);
}

if (arguments.ResultFile is not null)
{
    await result.WriteAsync(arguments.ResultFile, CancellationToken.None);
}

return result.State is UpdateState.Succeeded or UpdateState.UpToDate ? 0 : 1;

static StreamWriter? OpenLogFile(string? resultFile)
{
    if (resultFile is null)
    {
        return null;
    }

    var directory = Path.GetDirectoryName(resultFile);

    if (!string.IsNullOrEmpty(directory))
    {
        Directory.CreateDirectory(directory);
    }

    return new StreamWriter(Path.ChangeExtension(resultFile, ".log"), append: false) { AutoFlush = true };
}
