using DevHangar.Core.Abstractions;
using DevHangar.Core.Infrastructure;

namespace DevHangar.Core.Tests.Infrastructure;

public sealed class GitProcessEnvironmentTests : IDisposable
{
    private readonly string _dataDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        Directory.Delete(_dataDir, recursive: true);
    }

    [Fact]
    public void Build_ForAnSshKey_OffersOnlyThatKeyAndIgnoresTheAgent()
    {
        var options = new DevHangarOptions { DataDir = _dataDir, SshAuthSock = "/agent.sock" };
        var auth = new GitAuth("git", "", "PRIVATE");
        using var files = GitAuthFiles.Create(options, auth);

        var environment = GitProcessEnvironment.Build(options, auth, files);

        Assert.Contains($"-i \"{files.KeyFile?.Path}\"", environment["GIT_SSH_COMMAND"], StringComparison.Ordinal);
        Assert.Contains("IdentitiesOnly=yes", environment["GIT_SSH_COMMAND"], StringComparison.Ordinal);
        Assert.False(environment.ContainsKey("SSH_AUTH_SOCK"));
        Assert.False(environment.ContainsKey("GIT_ASKPASS"));
    }

    [Fact]
    public void Build_ForAToken_UsesAskPassAndKeepsTheAgent()
    {
        var options = new DevHangarOptions { DataDir = _dataDir, SshAuthSock = "/agent.sock" };
        var auth = new GitAuth("bot", "ghp_secret");
        using var files = GitAuthFiles.Create(options, auth);

        var environment = GitProcessEnvironment.Build(options, auth, files);

        Assert.Equal("/agent.sock", environment["SSH_AUTH_SOCK"]);
        Assert.Equal("ghp_secret", environment[AskPassScript.TokenVariable]);
        Assert.DoesNotContain("-i ", environment["GIT_SSH_COMMAND"], StringComparison.Ordinal);
    }

    [Fact]
    public void Dispose_DeletesTheKeyFile()
    {
        var options = new DevHangarOptions { DataDir = _dataDir };
        var files = GitAuthFiles.Create(options, new GitAuth("git", "", "PRIVATE"));
        var path = files.KeyFile!.Path;

        files.Dispose();

        Assert.False(File.Exists(path));
    }
}
