using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;

namespace DevHangar.Core.Workspaces;

public sealed class WorkspaceRuntimeService(IWorkspaceStore workspaces, IContainerEngine containers) : IWorkspaceRuntimeService
{
    public async Task<IReadOnlyList<PortView>> GetPortsAsync(string idOrSlug, CancellationToken cancellationToken)
    {
        var workspace = await workspaces.RequireAsync(idOrSlug, cancellationToken);
        var details = await InspectRunningAsync(workspace, cancellationToken);

        var metadata = ReadMetadata(details);
        var ports = new List<PortView>();

        foreach (var port in details.Ports)
        {
            var source = port.HostPort is null ? "Exposed" : "Published";
            ports.Add(new PortView(port.Port, port.Protocol, port.HostPort, source));
        }

        foreach (var forwarded in metadata.ForwardedPorts)
        {
            ports.Add(new PortView(forwarded, "tcp", null, "Forwarded"));
        }

        return ports.OrderBy(port => port.Port).ToList();
    }

    public async Task<IReadOnlyList<ComposeService>> GetServicesAsync(string idOrSlug, CancellationToken cancellationToken)
    {
        var workspace = await workspaces.RequireAsync(idOrSlug, cancellationToken);
        var container = await containers.FindWorkspaceContainerAsync(workspace.Id, cancellationToken);

        if (container is null)
        {
            return [];
        }

        return await containers.ListComposeServicesAsync(container.Id, cancellationToken);
    }

    public async Task<ITerminalSession> OpenTerminalAsync(string idOrSlug, int columns, int rows, CancellationToken cancellationToken)
    {
        var workspace = await workspaces.RequireAsync(idOrSlug, cancellationToken);
        var container = await RequireRunningContainerAsync(workspace, cancellationToken);
        var details = await containers.InspectAsync(container.Id, cancellationToken);
        var metadata = ReadMetadata(details);

        return await containers.OpenTerminalAsync(container.Id, metadata.RemoteUser, workspace.RemoteWorkspaceFolder, columns, rows, cancellationToken);
    }

    private async Task<ContainerDetails> InspectRunningAsync(Workspace workspace, CancellationToken cancellationToken)
    {
        var container = await RequireRunningContainerAsync(workspace, cancellationToken);

        return await containers.InspectAsync(container.Id, cancellationToken);
    }

    private async Task<ContainerInfo> RequireRunningContainerAsync(Workspace workspace, CancellationToken cancellationToken)
    {
        var container = await containers.FindWorkspaceContainerAsync(workspace.Id, cancellationToken);

        if (container is null || container.State != "running")
        {
            throw DevHangarException.Conflict("The workspace is not running.");
        }

        return container;
    }

    private static DevcontainerMetadata ReadMetadata(ContainerDetails details)
    {
        details.Labels.TryGetValue(DevcontainerMetadata.LabelName, out var label);

        return DevcontainerMetadata.Parse(label);
    }
}
