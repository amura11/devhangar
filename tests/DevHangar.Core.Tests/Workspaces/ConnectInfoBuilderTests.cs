using DevHangar.Core.Domain;
using DevHangar.Core.Workspaces;

namespace DevHangar.Core.Tests.Workspaces;

public class ConnectInfoBuilderTests
{
    [Fact]
    public void Build_WhenWorkspaceIsStopped_ReturnsWarningAndNoLink()
    {
        var workspace = new Workspace { Status = WorkspaceStatus.Stopped, ContainerName = "devhangar-demo" };

        var info = ConnectInfoBuilder.Build(workspace, "macmini");

        Assert.Null(info.VscodeUri);
        Assert.NotNull(info.Warning);
    }

    [Fact]
    public void Build_WhenNoSshAliasIsSet_ReturnsManualStepsOnly()
    {
        var workspace = RunningWorkspace();

        var info = ConnectInfoBuilder.Build(workspace, null);

        Assert.Null(info.VscodeUri);
        Assert.Contains(info.ManualSteps, step => step.Contains("devhangar-demo", StringComparison.Ordinal));
    }

    [Fact]
    public void Build_WhenRunningWithAlias_ReturnsNestedAttachUriForTheWorkspaceFolder()
    {
        var workspace = RunningWorkspace();

        var info = ConnectInfoBuilder.Build(workspace, "macmini");

        Assert.StartsWith("vscode://vscode-remote/attached-container+", info.VscodeUri, StringComparison.Ordinal);
        Assert.EndsWith("@ssh-remote+macmini/workspaces/demo", info.VscodeUri, StringComparison.Ordinal);
        Assert.StartsWith("code --folder-uri", info.CliCommand, StringComparison.Ordinal);
    }

    private static Workspace RunningWorkspace()
    {
        return new Workspace
        {
            Status = WorkspaceStatus.Running,
            ContainerName = "devhangar-demo",
            RemoteWorkspaceFolder = "/workspaces/demo",
        };
    }
}
