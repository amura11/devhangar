using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;
using DevHangar.Core.EnvVars;
using DevHangar.Core.Tests.Fakes;

namespace DevHangar.Core.Tests.EnvVars;

public class EnvironmentApplierTests
{
    private readonly FakeEnvironmentVariableStore _store = new();
    private readonly FakeContainerEngine _containers = new();
    private readonly Workspace _workspace = new() { Slug = "demo", DisplayName = "demo", RepoUrl = "u" };
    private readonly EnvironmentApplier _applier;

    public EnvironmentApplierTests()
    {
        _applier = new EnvironmentApplier(new EnvironmentResolver(_store, new ReversingSecretProtector()), _containers);
    }

    [Fact]
    public async Task Apply_WithoutVariables_RemovesTheFileSoDeletedVariablesDisappear()
    {
        await _applier.ApplyAsync(_workspace, "c1", NullLogSink.Instance, CancellationToken.None);

        var call = Assert.Single(_containers.ExecCalls);
        Assert.Equal(["rm", "-f", ProfileScript.Path], call.Command);
    }

    [Fact]
    public async Task Apply_GivesTheFileToTheRemoteUserAndKeepsValuesOutOfTheCommandLine()
    {
        _store.Items.Add(new EnvironmentVariable { Name = "A", Value = "topsecret" });
        var label = "[{\"remoteUser\":\"vscode\"}]";
        _containers.Details = new ContainerDetails(new Dictionary<string, string> { ["devcontainer.metadata"] = label }, []);

        await _applier.ApplyAsync(_workspace, "c1", NullLogSink.Instance, CancellationToken.None);

        var call = Assert.Single(_containers.ExecCalls);
        Assert.Equal("root", call.User);
        Assert.Contains("umask 077", call.Command[2], StringComparison.Ordinal);
        Assert.EndsWith($"chown vscode {ProfileScript.Path}", call.Command[2], StringComparison.Ordinal);
        Assert.DoesNotContain("topsecret", call.Command[2], StringComparison.Ordinal);
        Assert.Contains("export A='topsecret'", call.StandardInput, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("vscode; rm -rf /")]
    [InlineData("$(id)")]
    public void BuildWriteCommand_IgnoresAUserNameThatIsNotSafeToPutInACommand(string user)
    {
        var command = EnvironmentApplier.BuildWriteCommand(user);

        Assert.DoesNotContain("chown", command, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Apply_WhenTheWriteFails_LogsInsteadOfThrowing()
    {
        _store.Items.Add(new EnvironmentVariable { Name = "A", Value = "1" });
        _containers.ExecExitCode = 2;
        var log = new CollectingLogSink();

        await _applier.ApplyAsync(_workspace, "c1", log, CancellationToken.None);

        Assert.True(log.HasErrors);
    }
}
