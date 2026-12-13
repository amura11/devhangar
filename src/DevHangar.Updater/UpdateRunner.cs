using System.Diagnostics.CodeAnalysis;
using Docker.DotNet;
using Docker.DotNet.Models;

namespace DevHangar.Updater;

/// <summary>
/// Replaces one container with a fresh one from a newer image and puts the old one back if the new one does not come up healthy.
/// </summary>
public sealed class UpdateRunner(IDockerHost docker, IBakedConfigStore bakedConfigs, TextWriter log, TimeProvider timeProvider)
{
    private const string PreviousSuffix = "-previous";

    public async Task<UpdateResult> RunAsync(UpdateArguments arguments, CancellationToken cancellationToken)
    {
        var current = await docker.InspectContainerAsync(arguments.Container, cancellationToken);
        var name = current.Name.TrimStart('/');
        var imageReference = arguments.Image ?? current.Config.Image;

        Say($"Updating {name} to {imageReference}");

        var baked = await ReadBakedConfigAsync(current.Image, cancellationToken);

        Say("Pulling the image");
        await docker.PullImageAsync(imageReference, cancellationToken);

        var newImage = await docker.InspectImageAsync(imageReference, cancellationToken);

        if (newImage.ID == current.Image)
        {
            return Result(UpdateState.UpToDate, imageReference, current.Image, newImage.ID, "Already running the newest image.");
        }

        var parameters = ContainerRecreator.Build(current, baked, imageReference);

        return await ReplaceAsync(current, newImage, parameters, arguments, cancellationToken);
    }

    /// <summary>
    /// Asks Docker first. If it has forgotten the image, falls back to the copy DevHangar saved. Without either, stop before
    /// touching anything, because guessing would pin the old version's settings onto the new container.
    /// </summary>
    private async Task<Config> ReadBakedConfigAsync(string imageId, CancellationToken cancellationToken)
    {
        try
        {
            var image = await docker.InspectImageAsync(imageId, cancellationToken);

            return image.Config ?? new Config();
        }
        catch (DockerImageNotFoundException)
        {
            Say("Docker no longer has the running image; using the saved copy of its configuration");
        }

        var saved = await bakedConfigs.LoadAsync(imageId, cancellationToken);

        return saved ?? throw new InvalidOperationException(
            "Docker no longer has the image this container runs from, and no saved copy of its configuration exists. "
            + "Recreate the container once with 'docker compose up -d' and try again.");
    }

    private async Task<UpdateResult> ReplaceAsync(
        ContainerInspectResponse current,
        ImageInspectResponse newImage,
        CreateContainerParameters parameters,
        UpdateArguments arguments,
        CancellationToken cancellationToken)
    {
        var name = parameters.Name;
        var previousName = $"{name}{PreviousSuffix}";
        string? newId = null;

        Say($"Stopping the old container and keeping it as {previousName}");
        await docker.RenameContainerAsync(current.ID, previousName, cancellationToken);
        await docker.StopContainerAsync(current.ID, cancellationToken);

        try
        {
            Say("Creating and starting the new container");
            newId = await docker.CreateContainerAsync(parameters, cancellationToken);
            await docker.StartContainerAsync(newId, cancellationToken);

            Say("Waiting for it to become healthy");
            var healthy = await docker.WaitUntilHealthyAsync(newId, arguments.HealthTimeout, cancellationToken);

            if (healthy)
            {
                return await FinishAsync(current, newImage, parameters.Image, cancellationToken);
            }

            return await RollBackAsync(current, newId, parameters, newImage, "The new container did not become healthy.", cancellationToken);
        }
        catch (Exception exception) when (IsRecoverable(exception))
        {
            return await RollBackAsync(current, newId, parameters, newImage, $"Starting the new container failed: {exception.Message}", CancellationToken.None);
        }
    }

    private async Task<UpdateResult> FinishAsync(ContainerInspectResponse current, ImageInspectResponse newImage, string imageReference, CancellationToken cancellationToken)
    {
        Say("Healthy. Removing the old container");
        await docker.RemoveContainerAsync(current.ID, cancellationToken);

        return Result(UpdateState.Succeeded, imageReference, current.Image, newImage.ID, "Updated.");
    }

    private async Task<UpdateResult> RollBackAsync(
        ContainerInspectResponse current,
        string? newId,
        CreateContainerParameters parameters,
        ImageInspectResponse newImage,
        string reason,
        CancellationToken cancellationToken)
    {
        Say($"{reason} Rolling back");

        try
        {
            await RemoveNewContainerAsync(newId, cancellationToken);
            await docker.RenameContainerAsync(current.ID, parameters.Name, cancellationToken);
            await docker.StartContainerAsync(current.ID, cancellationToken);
        }
        catch (Exception exception) when (IsRecoverable(exception))
        {
            var message = $"{reason} Rolling back failed too ({exception.Message}). The old container still exists as {parameters.Name}{PreviousSuffix}; start it by hand.";

            return Result(UpdateState.Failed, parameters.Image, current.Image, newImage.ID, message);
        }

        return Result(UpdateState.RolledBack, parameters.Image, current.Image, newImage.ID, $"{reason} The previous version is running again.");
    }

    private async Task RemoveNewContainerAsync(string? newId, CancellationToken cancellationToken)
    {
        if (newId is null)
        {
            return;
        }

        await docker.StopContainerAsync(newId, cancellationToken);
        await docker.RemoveContainerAsync(newId, cancellationToken);
    }

    private UpdateResult Result(UpdateState state, string image, string? previousId, string? newId, string message)
    {
        Say(message);

        return new UpdateResult(state, image, previousId, newId, message, timeProvider.GetUtcNow());
    }

    private void Say(string message)
    {
        log.WriteLine($"[{timeProvider.GetUtcNow():HH:mm:ss}] {message}");
    }

    [SuppressMessage("Design", "CA1031", Justification = "Any failure while replacing the container must lead to a rollback.")]
    private static bool IsRecoverable(Exception exception)
    {
        return exception is not OperationCanceledException;
    }
}
