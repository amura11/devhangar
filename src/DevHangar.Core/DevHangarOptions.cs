namespace DevHangar.Core;

public class DevHangarOptions
{
    /// <summary>
    /// Must be mounted at the same absolute path inside and outside the DevHangar container (design §5.2).
    /// </summary>
    public string DataDir { get; set; } = "";

    public string? SshAuthSock { get; set; }

    /// <summary>
    /// The port of the built-in SSH server for VS Code (DEVHANGAR_SSH_PORT). 0 turns it off.
    /// </summary>
    public int SshPort { get; set; } = 2222;

    /// <summary>
    /// The sshd program the built-in SSH server runs.
    /// </summary>
    public string SshdPath { get; set; } = "/usr/sbin/sshd";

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

    /// <summary>
    /// Whether the UI and API need the admin password. DEVHANGAR_AUTH=disabled turns it off, for people who put
    /// their own authentication in front of DevHangar.
    /// </summary>
    public bool AuthRequired { get; set; } = true;

    /// <summary>
    /// A password from the environment (DEVHANGAR_ADMIN_PASSWORD). It takes precedence over one set in the UI.
    /// </summary>
    public string? AdminPassword { get; set; }

    /// <summary>
    /// Forget the stored password at startup and print a new setup token (DEVHANGAR_RESET_PASSWORD=1).
    /// </summary>
    public bool ResetPassword { get; set; }
}
