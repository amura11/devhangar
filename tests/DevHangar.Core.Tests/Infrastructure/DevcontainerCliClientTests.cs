using DevHangar.Core.Infrastructure;

namespace DevHangar.Core.Tests.Infrastructure;

public class DevcontainerCliClientTests
{
    [Fact]
    public void ParseUpResult_WithSuccessLineAfterNoise_ReturnsContainerAndFolder()
    {
        var stdout = "some noise\n{\"outcome\":\"success\",\"containerId\":\"abc123\",\"remoteWorkspaceFolder\":\"/workspaces/demo\"}\n";

        var result = DevcontainerCliClient.ParseUpResult(stdout);

        Assert.NotNull(result);
        Assert.Equal("abc123", result.ContainerId);
        Assert.Equal("/workspaces/demo", result.RemoteWorkspaceFolder);
    }

    [Fact]
    public void ParseUpResult_WithErrorOutcome_ReturnsNull()
    {
        var stdout = "{\"outcome\":\"error\",\"message\":\"boom\"}\n";

        var result = DevcontainerCliClient.ParseUpResult(stdout);

        Assert.Null(result);
    }

    [Fact]
    public void ParseUpResult_WithNoJson_ReturnsNull()
    {
        var result = DevcontainerCliClient.ParseUpResult("nothing useful\n");

        Assert.Null(result);
    }
}
