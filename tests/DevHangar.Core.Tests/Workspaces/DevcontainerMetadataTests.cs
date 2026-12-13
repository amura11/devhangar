using DevHangar.Core.Workspaces;

namespace DevHangar.Core.Tests.Workspaces;

public class DevcontainerMetadataTests
{
    [Fact]
    public void Parse_ReadsLastRemoteUserAndDistinctPorts()
    {
        var label = "[{\"remoteUser\":\"root\",\"forwardPorts\":[3000]},{\"remoteUser\":\"vscode\",\"forwardPorts\":[3000,8080]}]";

        var metadata = DevcontainerMetadata.Parse(label);

        Assert.Equal("vscode", metadata.RemoteUser);
        Assert.Equal([3000, 8080], metadata.ForwardedPorts);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not json")]
    public void Parse_WithMissingOrBrokenLabel_ReturnsEmpty(string? label)
    {
        var metadata = DevcontainerMetadata.Parse(label);

        Assert.Null(metadata.RemoteUser);
        Assert.Empty(metadata.ForwardedPorts);
    }
}
