using Docker.DotNet.Models;
using Newtonsoft.Json;

namespace DevHangar.Updater;

/// <summary>
/// Turns a running container back into create parameters for a new image. Everything the user chose is kept (mounts,
/// ports, environment, restart policy, networks, labels). Settings that merely came from the old image are dropped,
/// so the new image's own values apply instead of pinning the old ones.
/// </summary>
public static class ContainerRecreator
{
    private const int ShortIdLength = 12;

    public static CreateContainerParameters Build(ContainerInspectResponse container, Config baked, string imageReference)
    {
        var json = JsonConvert.SerializeObject(container.Config);
        var parameters = JsonConvert.DeserializeObject<CreateContainerParameters>(json) ?? new CreateContainerParameters();

        parameters.Name = container.Name.TrimStart('/');
        parameters.Image = imageReference;
        parameters.HostConfig = container.HostConfig;
        parameters.NetworkingConfig = BuildNetworking(container);

        RemoveInheritedSettings(parameters, baked);

        if (container.Config.Hostname == ShortId(container.ID))
        {
            parameters.Hostname = null;
        }

        return parameters;
    }

    private static void RemoveInheritedSettings(CreateContainerParameters parameters, Config baked)
    {
        parameters.Env = Subtract(parameters.Env, baked.Env);
        parameters.Labels = SubtractLabels(parameters.Labels, baked.Labels);

        parameters.Cmd = SameJson(parameters.Cmd, baked.Cmd) ? null : parameters.Cmd;
        parameters.Entrypoint = SameJson(parameters.Entrypoint, baked.Entrypoint) ? null : parameters.Entrypoint;
        parameters.Healthcheck = SameJson(parameters.Healthcheck, baked.Healthcheck) ? null : parameters.Healthcheck;
        parameters.Volumes = SameJson(parameters.Volumes, baked.Volumes) ? null : parameters.Volumes;
        parameters.ExposedPorts = SameJson(parameters.ExposedPorts, baked.ExposedPorts) ? null : parameters.ExposedPorts;

        parameters.WorkingDir = parameters.WorkingDir == baked.WorkingDir ? null : parameters.WorkingDir;
        parameters.User = parameters.User == baked.User ? null : parameters.User;
    }

    private static List<string>? Subtract(IList<string>? values, IList<string>? inherited)
    {
        if (values is null)
        {
            return null;
        }

        var remaining = values.Where(value => inherited is null || !inherited.Contains(value)).ToList();

        return remaining.Count == 0 ? null : remaining;
    }

    private static Dictionary<string, string>? SubtractLabels(IDictionary<string, string>? labels, IDictionary<string, string>? inherited)
    {
        if (labels is null)
        {
            return null;
        }

        var remaining = new Dictionary<string, string>();

        foreach (var label in labels)
        {
            var isInherited = inherited is not null && inherited.TryGetValue(label.Key, out var value) && value == label.Value;

            if (!isInherited)
            {
                remaining[label.Key] = label.Value;
            }
        }

        return remaining;
    }

    private static bool SameJson(object? left, object? right)
    {
        return JsonConvert.SerializeObject(left) == JsonConvert.SerializeObject(right);
    }

    private static NetworkingConfig BuildNetworking(ContainerInspectResponse container)
    {
        var endpoints = new Dictionary<string, EndpointSettings>();
        var networks = container.NetworkSettings?.Networks;

        if (networks is null)
        {
            return new NetworkingConfig { EndpointsConfig = endpoints };
        }

        foreach (var network in networks)
        {
            endpoints[network.Key] = CopyEndpoint(network.Value, container.ID);
        }

        return new NetworkingConfig { EndpointsConfig = endpoints };
    }

    /// <summary>
    /// Keeps only what the user configured. Addresses and ids are assigned fresh, and the old container's id is
    /// one of its network aliases, which must not carry over.
    /// </summary>
    private static EndpointSettings CopyEndpoint(EndpointSettings endpoint, string containerId)
    {
        var shortId = ShortId(containerId);
        var aliases = endpoint.Aliases?.Where(alias => alias != shortId).ToList();

        return new EndpointSettings
        {
            Aliases = aliases,
            Links = endpoint.Links,
            DriverOpts = endpoint.DriverOpts,
        };
    }

    private static string ShortId(string id)
    {
        return id.Length > ShortIdLength ? id[..ShortIdLength] : id;
    }
}
