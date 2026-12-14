namespace DevHangar.Core;

public class DevHangarOptions
{
    /// <summary>
    /// Must be mounted at the same absolute path inside and outside the DevHangar container (design §5.2).
    /// </summary>
    public string DataDir { get; set; } = "";

    public string? SshAuthSock { get; set; }

    public string DockerHost { get; set; } = "unix:///var/run/docker.sock";

    public string DevcontainerCli { get; set; } = "devcontainer";

    /// <summary>
    /// The version baked into the image at build time. "dev" when running from source.
    /// </summary>
    public string Version { get; set; } = "dev";

    /// <summary>
    /// The updater helper's image. Null derives it from DevHangar's own image name by adding "-updater".
    /// </summary>
    public string? UpdaterImage { get; set; }

    /// <summary>
    /// Whether DevHangar may replace itself. Checking for a new version works either way. The deployed image turns
    /// this off unless DEVHANGAR_SELF_UPDATE is set, because Unraid, Portainer and similar tools manage the container.
    /// </summary>
    public bool SelfUpdateEnabled { get; set; } = true;
}
