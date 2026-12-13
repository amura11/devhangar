using System.Text.Json;
using DevHangar.Core.Abstractions;
using DevHangar.Core.Infrastructure;

namespace DevHangar.Core.Disk;

public sealed class DiskService(IProcessRunner processRunner) : IDiskService
{
    public async Task<IReadOnlyList<DiskUsageEntry>> GetUsageAsync(CancellationToken cancellationToken)
    {
        var result = await RunDockerAsync(["system", "df", "--format", "{{json .}}"], cancellationToken);
        var entries = new List<DiskUsageEntry>();

        foreach (var line in result.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            entries.Add(ParseLine(line));
        }

        return entries;
    }

    public async Task<string> PruneAsync(PruneTarget target, CancellationToken cancellationToken)
    {
        string[] arguments = ["image", "prune", "--force"];

        if (target == PruneTarget.BuildCache)
        {
            arguments = ["builder", "prune", "--force"];
        }

        var output = await RunDockerAsync(arguments, cancellationToken);

        return output.Trim();
    }

    private static DiskUsageEntry ParseLine(string line)
    {
        using var document = JsonDocument.Parse(line);
        var root = document.RootElement;

        return new DiskUsageEntry(
            Read(root, "Type"),
            Read(root, "TotalCount"),
            Read(root, "Active"),
            Read(root, "Size"),
            Read(root, "Reclaimable"));
    }

    private static string Read(JsonElement element, string name)
    {
        var found = element.TryGetProperty(name, out var property);

        return found ? property.ToString() : "";
    }

    private async Task<string> RunDockerAsync(string[] arguments, CancellationToken cancellationToken)
    {
        var sink = new StringLogSink();
        var result = await processRunner.RunAsync(new ProcessRequest("docker", arguments), sink, cancellationToken);

        if (result.ExitCode != 0)
        {
            throw new DevHangarException($"docker {arguments[0]} failed: {sink}");
        }

        return result.Stdout;
    }
}
