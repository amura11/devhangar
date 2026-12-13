using System.Net;
using Docker.DotNet;
using Docker.DotNet.Models;
using Newtonsoft.Json;

namespace DevHangar.Core.Updates;

public sealed class DockerSelfUpdateHost(DevHangarOptions options) : ISelfUpdateHost, IDisposable
{
    public const string UpdaterContainerName = "devhangar-updater";

    private const string MountInfoPath = "/proc/self/mountinfo";
    private const string DefaultSocket = "/var/run/docker.sock";

    private readonly DockerClient _client = new DockerClientConfiguration(new Uri(options.DockerHost)).CreateClient();

    public async Task<SelfContainer?> FindSelfAsync(CancellationToken cancellationToken)
    {
        var id = DetectOwnId();

        if (id is null)
        {
            return null;
        }

        ContainerInspectResponse container;

        try
        {
            container = await _client.Containers.InspectContainerAsync(id, cancellationToken);
        }
        catch (DockerContainerNotFoundException)
        {
            return null;
        }

        var image = ImageReference.Parse(container.Config.Image);
        var running = await TryInspectImageAsync(container.Image, cancellationToken);
        var digests = ReadDigests(running, image);
        var newerPulled = await IsNewerImagePulledAsync(container, image, cancellationToken);

        return new SelfContainer(container.ID, container.Name.TrimStart('/'), image, digests, newerPulled, FindSocketSource(container));
    }

    public async Task SaveImageSnapshotAsync(string directory, CancellationToken cancellationToken)
    {
        var id = DetectOwnId();

        if (id is null)
        {
            return;
        }

        var container = await _client.Containers.InspectContainerAsync(id, cancellationToken);
        var path = Path.Combine(directory, $"baked-{container.Image.Replace("sha256:", "", StringComparison.Ordinal)}.json");

        if (File.Exists(path))
        {
            return;
        }

        var image = await TryInspectImageAsync(container.Image, cancellationToken);

        if (image is null)
        {
            return;
        }

        Directory.CreateDirectory(directory);
        await File.WriteAllTextAsync(path, JsonConvert.SerializeObject(image.Config), cancellationToken);
    }

    public Task PullAsync(ImageReference image, CancellationToken cancellationToken)
    {
        var parameters = new ImagesCreateParameters { FromImage = $"{image.Registry}/{image.Repository}", Tag = image.Tag };

        return _client.Images.CreateImageAsync(parameters, null, new Progress<JSONMessage>(), cancellationToken);
    }

    public async Task<bool> IsUpdaterRunningAsync(CancellationToken cancellationToken)
    {
        try
        {
            var updater = await _client.Containers.InspectContainerAsync(UpdaterContainerName, cancellationToken);

            return updater.State.Running;
        }
        catch (DockerContainerNotFoundException)
        {
            return false;
        }
    }

    public async Task StartUpdaterAsync(UpdaterLaunch launch, CancellationToken cancellationToken)
    {
        await RemoveLeftoverUpdaterAsync(cancellationToken);

        var parameters = BuildUpdaterParameters(launch);
        var created = await _client.Containers.CreateContainerAsync(parameters, cancellationToken);

        await _client.Containers.StartContainerAsync(created.ID, new ContainerStartParameters(), cancellationToken);
    }

    public void Dispose()
    {
        _client.Dispose();
    }

    private static CreateContainerParameters BuildUpdaterParameters(UpdaterLaunch launch)
    {
        var command = new List<string> { "--container", launch.TargetContainerId, "--result", launch.ResultFile, "--baked-dir", launch.BakedDirectory };

        if (launch.Image is not null)
        {
            command.Add("--image");
            command.Add(launch.Image);
        }

        return new CreateContainerParameters
        {
            Name = UpdaterContainerName,
            Image = launch.UpdaterImage,
            Cmd = command,
            Labels = new Dictionary<string, string> { ["devhangar.updater"] = "true" },
            HostConfig = new HostConfig
            {
                AutoRemove = true,
                Binds =
                [
                    $"{launch.DockerSocketSource}:{DefaultSocket}",
                    $"{launch.DataDirectory}:{launch.DataDirectory}",
                ],
            },
        };
    }

    private async Task RemoveLeftoverUpdaterAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _client.Containers.RemoveContainerAsync(UpdaterContainerName, new ContainerRemoveParameters { Force = true }, cancellationToken);
        }
        catch (DockerContainerNotFoundException)
        {
            // Nothing left over.
        }
    }

    private static string? DetectOwnId()
    {
        var mountInfo = File.Exists(MountInfoPath) ? File.ReadLines(MountInfoPath) : [];

        return SelfContainerId.Detect(mountInfo, Environment.GetEnvironmentVariable("HOSTNAME"));
    }

    private async Task<ImageInspectResponse?> TryInspectImageAsync(string reference, CancellationToken cancellationToken)
    {
        try
        {
            return await _client.Images.InspectImageAsync(reference, cancellationToken);
        }
        catch (DockerImageNotFoundException)
        {
            // Docker's containerd image store forgets an image once its tag moves on, even while a container runs from it.
            return null;
        }
    }

    private async Task<bool> IsNewerImagePulledAsync(ContainerInspectResponse container, ImageReference? image, CancellationToken cancellationToken)
    {
        if (image is null)
        {
            return false;
        }

        var tagged = await TryInspectImageAsync(image.ToString(), cancellationToken);

        return tagged is not null && tagged.ID != container.Image;
    }

    private static List<string> ReadDigests(ImageInspectResponse? running, ImageReference? image)
    {
        var digests = new List<string>();

        if (running is null || image is null)
        {
            return digests;
        }

        foreach (var repoDigest in running.RepoDigests ?? [])
        {
            var at = repoDigest.IndexOf('@', StringComparison.Ordinal);

            if (at >= 0 && RepositoryMatches(repoDigest[..at], image))
            {
                digests.Add(repoDigest[(at + 1)..]);
            }
        }

        return digests;
    }

    private static bool RepositoryMatches(string repoDigestName, ImageReference image)
    {
        var parsed = ImageReference.Parse(repoDigestName);

        return parsed is not null && parsed.Registry == image.Registry && parsed.Repository == image.Repository;
    }

    private static string FindSocketSource(ContainerInspectResponse container)
    {
        var mount = container.Mounts?.FirstOrDefault(candidate => candidate.Destination == DefaultSocket);

        return mount?.Source ?? DefaultSocket;
    }
}
