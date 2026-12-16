using DevHangar.Core.Domain;
using DevHangar.Core.Git;
using DevHangar.Core.Tests.Fakes;

namespace DevHangar.Core.Tests.Git;

public class GitAuthProviderTests
{
    private readonly FakeCredentialStore _credentials = new();
    private readonly GitAuthProvider _provider;

    public GitAuthProviderTests()
    {
        _provider = new GitAuthProvider(_credentials, new ReversingSecretProtector());
    }

    [Fact]
    public async Task GetAuth_ForAToken_ReturnsTheUsernameAndToken()
    {
        var credential = Add(CredentialKind.Token, "bot", "ghp_secret");

        var auth = await _provider.GetAuthAsync(credential.Id, CancellationToken.None);

        Assert.Equal("bot", auth?.Username);
        Assert.Equal("ghp_secret", auth?.Token);
        Assert.Null(auth?.SshPrivateKey);
    }

    [Fact]
    public async Task GetAuth_ForAnSshKey_ReturnsThePrivateKeyAndNoToken()
    {
        var credential = Add(CredentialKind.SshKey, null, "PRIVATE");

        var auth = await _provider.GetAuthAsync(credential.Id, CancellationToken.None);

        Assert.Equal("PRIVATE", auth?.SshPrivateKey);
        Assert.Equal("", auth?.Token);
    }

    [Fact]
    public async Task GetAuth_WithNoCredential_ReturnsNull()
    {
        var auth = await _provider.GetAuthAsync((Guid?)null, CancellationToken.None);

        Assert.Null(auth);
    }

    private GitCredential Add(CredentialKind kind, string? username, string secret)
    {
        var credential = new GitCredential
        {
            Kind = kind,
            Host = "github.com",
            Username = username,
            EncryptedSecret = new ReversingSecretProtector().Protect(secret),
        };
        _credentials.Add(credential);

        return credential;
    }
}
