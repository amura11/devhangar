namespace DevHangar.Core.Git;

public enum GitAuthFailureKind
{
    None,

    /// <summary>An HTTPS server asked for a login and git had none to give.</summary>
    HttpLoginRequired,

    /// <summary>An HTTPS server turned down the username and token git sent.</summary>
    HttpLoginRejected,

    /// <summary>An SSH server accepted none of the keys git offered.</summary>
    SshKeyRejected,
}
