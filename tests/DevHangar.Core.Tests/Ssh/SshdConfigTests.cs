using DevHangar.Core.Ssh;

namespace DevHangar.Core.Tests.Ssh;

public class SshdConfigTests
{
    private readonly string _config = SshdConfig.Build(new DevHangarOptions { DataDir = "/srv/dh", SshPort = 2345 });

    [Fact]
    public void Build_UsesTheConfiguredPort()
    {
        Assert.Contains("Port 2345", _config, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_KeepsKeysAndHostKeyInTheDataDirectory()
    {
        Assert.Contains("HostKey /srv/dh/ssh/ssh_host_ed25519_key", _config, StringComparison.Ordinal);
        Assert.Contains("AuthorizedKeysFile /srv/dh/ssh/authorized_keys", _config, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_AllowsOnlyKeyLoginButKeepsForwardingForVsCode()
    {
        Assert.Contains("PasswordAuthentication no", _config, StringComparison.Ordinal);
        Assert.Contains("KbdInteractiveAuthentication no", _config, StringComparison.Ordinal);
        Assert.Contains("AllowTcpForwarding yes", _config, StringComparison.Ordinal);
    }
}
