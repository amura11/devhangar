using System.Collections.ObjectModel;
using DevHangar.Core.Updates;

namespace DevHangar.Core.Tests.Fakes;

public sealed class FakeSelfUpdateHost : ISelfUpdateHost
{
    public SelfContainer? Self { get; set; } = new(
        "self-id",
        "devhangar",
        ImageReference.Parse("ghcr.io/o/devhangar:latest"),
        ["sha256:old"],
        false,
        "/var/run/docker.sock");

    public bool UpdaterRunning { get; set; }

    public Collection<string> Pulled { get; } = [];

    public Collection<UpdaterLaunch> Launches { get; } = [];

    public Task<SelfContainer?> FindSelfAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(Self);
    }

    public Task SaveImageSnapshotAsync(string directory, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    public Task PullAsync(ImageReference image, CancellationToken cancellationToken)
    {
        Pulled.Add(image.ToString());

        return Task.CompletedTask;
    }

    public Task<bool> IsUpdaterRunningAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(UpdaterRunning);
    }

    public Task StartUpdaterAsync(UpdaterLaunch launch, CancellationToken cancellationToken)
    {
        Launches.Add(launch);

        return Task.CompletedTask;
    }
}
