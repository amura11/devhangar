using Docker.DotNet.Models;

namespace DevHangar.Updater.Tests;

public class ContainerRecreatorTests
{
    [Fact]
    public void Build_KeepsWhatTheUserChose()
    {
        var container = CreateContainer();
        container.Config.Env = ["TZ=UTC", "ASPNETCORE_HTTP_PORTS=8080"];
        container.HostConfig = new HostConfig
        {
            Binds = ["/srv/data:/srv/data"],
            RestartPolicy = new RestartPolicy { Name = RestartPolicyKind.UnlessStopped },
        };
        var image = new Config { Env = ["ASPNETCORE_HTTP_PORTS=8080"] };

        var parameters = ContainerRecreator.Build(container, image, "ghcr.io/o/devhangar:latest");

        Assert.Equal("devhangar", parameters.Name);
        Assert.Equal(["TZ=UTC"], parameters.Env);
        Assert.Equal(["/srv/data:/srv/data"], parameters.HostConfig.Binds);
        Assert.Equal(RestartPolicyKind.UnlessStopped, parameters.HostConfig.RestartPolicy.Name);
    }

    [Fact]
    public void Build_DropsSettingsThatOnlyCameFromTheOldImage()
    {
        var container = CreateContainer();
        container.Config.Cmd = ["serve"];
        container.Config.WorkingDir = "/app";
        container.Config.Labels = new Dictionary<string, string>
        {
            ["org.opencontainers.image.version"] = "1.0.0",
            ["com.docker.compose.service"] = "devhangar",
        };
        var image = new Config
        {
            Cmd = ["serve"],
            WorkingDir = "/app",
            Labels = new Dictionary<string, string> { ["org.opencontainers.image.version"] = "1.0.0" },
        };

        var parameters = ContainerRecreator.Build(container, image, "ghcr.io/o/devhangar:latest");

        Assert.Null(parameters.Cmd);
        Assert.Null(parameters.WorkingDir);
        Assert.Equal(["com.docker.compose.service"], parameters.Labels.Keys);
    }

    [Fact]
    public void Build_DropsTheOldContainersIdFromHostnameAndNetworkAliases()
    {
        var container = CreateContainer();
        container.Config.Hostname = "0123456789ab";
        container.NetworkSettings.Networks = new Dictionary<string, EndpointSettings>
        {
            ["proxy"] = new() { Aliases = ["devhangar", "0123456789ab"], IPAddress = "172.20.0.5" },
        };

        var parameters = ContainerRecreator.Build(container, new Config(), "img");

        Assert.Null(parameters.Hostname);
        var endpoint = parameters.NetworkingConfig.EndpointsConfig["proxy"];
        Assert.Equal(["devhangar"], endpoint.Aliases);
        Assert.Null(endpoint.IPAddress);
    }

    private static ContainerInspectResponse CreateContainer()
    {
        return new ContainerInspectResponse
        {
            ID = "0123456789abcdef0123",
            Name = "/devhangar",
            Config = new Config { Image = "ghcr.io/o/devhangar:latest" },
            HostConfig = new HostConfig(),
            NetworkSettings = new NetworkSettings { Networks = new Dictionary<string, EndpointSettings>() },
        };
    }
}
