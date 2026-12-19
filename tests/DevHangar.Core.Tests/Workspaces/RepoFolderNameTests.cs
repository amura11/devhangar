using DevHangar.Core.Workspaces;

namespace DevHangar.Core.Tests.Workspaces;

public class RepoFolderNameTests
{
    [Theory]
    [InlineData("git@github.com:amura11/open-dance-pad.git", "open-dance-pad")]
    [InlineData("https://github.com/Amura11/Open.Dance_Pad", "Open.Dance_Pad")]
    [InlineData("https://github.com/owner/repo/", "repo")]
    [InlineData("ssh://git@host:2222/owner/my-app.git", "my-app")]
    public void FromRepoUrl_WithCommonRemoteFormats_ReturnsRepoName(string repoUrl, string expected)
    {
        var name = RepoFolderName.FromRepoUrl(repoUrl);

        Assert.Equal(expected, name);
    }

    [Theory]
    [InlineData("https://example.com/owner/my cool+app", "my-cool-app")]
    [InlineData("https://example.com/owner/.dotfiles", "dotfiles")]
    [InlineData("https://example.com/owner/---", "repo")]
    public void FromRepoUrl_WithUnusualRepoName_ReturnsSafeFolderName(string repoUrl, string expected)
    {
        var name = RepoFolderName.FromRepoUrl(repoUrl);

        Assert.Equal(expected, name);
    }

    [Theory]
    [InlineData("git@github.com:owner/ops.git", "ops-repo")]
    [InlineData("git@github.com:owner/Logs.git", "Logs-repo")]
    public void FromRepoUrl_WhenRepoNameIsReserved_AddsSuffix(string repoUrl, string expected)
    {
        var name = RepoFolderName.FromRepoUrl(repoUrl);

        Assert.Equal(expected, name);
    }

    [Theory]
    [InlineData("my-app")]
    [InlineData("My.App_2")]
    [InlineData("repo")]
    public void Validate_WithValidName_ReturnsIt(string requested)
    {
        var name = RepoFolderName.Validate($"  {requested} ");

        Assert.Equal(requested, name);
    }

    [Theory]
    [InlineData("")]
    [InlineData(".")]
    [InlineData("..")]
    [InlineData(".hidden")]
    [InlineData("-flag")]
    [InlineData("a/b")]
    [InlineData("a\\b")]
    [InlineData("has space")]
    public void Validate_WithUnsafeName_ThrowsInvalid(string requested)
    {
        var exception = Assert.Throws<DevHangarException>(() => RepoFolderName.Validate(requested));

        Assert.Equal(DevHangarErrorKind.Invalid, exception.Kind);
    }

    [Theory]
    [InlineData("ops")]
    [InlineData("OPS")]
    [InlineData("tmp")]
    public void Validate_WithReservedName_ThrowsInvalid(string requested)
    {
        var exception = Assert.Throws<DevHangarException>(() => RepoFolderName.Validate(requested));

        Assert.Equal(DevHangarErrorKind.Invalid, exception.Kind);
    }

    [Fact]
    public void Validate_WithNameOverOneHundredCharacters_ThrowsInvalid()
    {
        var requested = new string('a', 101);

        var exception = Assert.Throws<DevHangarException>(() => RepoFolderName.Validate(requested));

        Assert.Equal(DevHangarErrorKind.Invalid, exception.Kind);
    }
}
