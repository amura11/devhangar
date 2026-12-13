using DevHangar.Core.Git;

namespace DevHangar.Core.Tests.Git;

public class GitRemoteTests
{
    [Theory]
    [InlineData("git@github.com:owner/repo.git", "github.com", 22)]
    [InlineData("ssh://git@example.com:2222/owner/repo.git", "example.com", 2222)]
    [InlineData("ssh://git@example.com/owner/repo.git", "example.com", 22)]
    public void TryGetSshEndpoint_WithSshRemote_ReturnsHostAndPort(string url, string expectedHost, int expectedPort)
    {
        var found = GitRemote.TryGetSshEndpoint(url, out var host, out var port);

        Assert.True(found);
        Assert.Equal(expectedHost, host);
        Assert.Equal(expectedPort, port);
    }

    [Theory]
    [InlineData("https://github.com/owner/repo.git")]
    [InlineData("/srv/repos/local")]
    [InlineData("file:///srv/repos/local")]
    public void TryGetSshEndpoint_WithNonSshRemote_ReturnsFalse(string url)
    {
        var found = GitRemote.TryGetSshEndpoint(url, out _, out _);

        Assert.False(found);
    }
}
