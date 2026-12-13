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
}
