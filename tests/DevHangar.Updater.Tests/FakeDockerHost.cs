using System.Collections.ObjectModel;
using Docker.DotNet.Models;

namespace DevHangar.Updater.Tests;

public sealed class FakeDockerHost : IDockerHost
{
    public const string OldImageId = "sha256:old";
    public const string NewImageId = "sha256:new";

    public Collection<string> Calls { get; } = [];

    public ContainerInspectResponse Current { get; set; } = CreateCurrent();

    public ImageInspectResponse OldImage { get; set; } = new() { ID = OldImageId, Config = new Config() };

    public string ImageIdAfterPull { get; set; } = NewImageId;

    public bool Healthy { get; set; } = true;

    public bool CreateFails { get; set; }

    public bool OldImageMissing { get; set; }

    public CreateContainerParameters? Created { get; private set; }

    public Task<ContainerInspectResponse> InspectContainerAsync(string nameOrId, CancellationToken cancellationToken)
    {
        return Task.FromResult(Current);
    }

    public Task<ImageInspectResponse> InspectImageAsync(string reference, CancellationToken cancellationToken)
    {
        var isNew = Calls.Contains("pull:" + reference);

        if (!isNew && OldImageMissing)
        {
            throw new Docker.DotNet.DockerImageNotFoundException(System.Net.HttpStatusCode.NotFound, "No such image");
        }

        var image = isNew ? new ImageInspectResponse { ID = ImageIdAfterPull, Config = new Config() } : OldImage;

        return Task.FromResult(image);
    }

    public Task PullImageAsync(string reference, CancellationToken cancellationToken)
    {
        Calls.Add("pull:" + reference);

        return Task.CompletedTask;
    }

    public Task RenameContainerAsync(string nameOrId, string newName, CancellationToken cancellationToken)
    {
        Calls.Add($"rename:{nameOrId}->{newName}");

        return Task.CompletedTask;
    }

    public Task StopContainerAsync(string nameOrId, CancellationToken cancellationToken)
    {
        Calls.Add("stop:" + nameOrId);

        return Task.CompletedTask;
    }

    public Task<string> CreateContainerAsync(CreateContainerParameters parameters, CancellationToken cancellationToken)
    {
        if (CreateFails)
        {
            throw new InvalidOperationException("port is already allocated");
        }

        Created = parameters;
        Calls.Add("create:" + parameters.Name);

        return Task.FromResult("new-container");
    }

    public Task StartContainerAsync(string nameOrId, CancellationToken cancellationToken)
    {
        Calls.Add("start:" + nameOrId);

        return Task.CompletedTask;
    }

    public Task RemoveContainerAsync(string nameOrId, CancellationToken cancellationToken)
    {
        Calls.Add("remove:" + nameOrId);

        return Task.CompletedTask;
    }

    public Task<bool> WaitUntilHealthyAsync(string nameOrId, TimeSpan timeout, CancellationToken cancellationToken)
    {
        return Task.FromResult(Healthy);
    }

    private static ContainerInspectResponse CreateCurrent()
    {
        return new ContainerInspectResponse
        {
            ID = "old-container-id-0123456789",
            Name = "/devhangar",
            Image = OldImageId,
            Config = new Config { Image = "ghcr.io/o/devhangar:latest", Hostname = "old-container" },
            HostConfig = new HostConfig(),
            NetworkSettings = new NetworkSettings { Networks = new Dictionary<string, EndpointSettings>() },
        };
    }
}
