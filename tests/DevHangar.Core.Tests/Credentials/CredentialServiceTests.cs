using DevHangar.Core.Credentials;
using DevHangar.Core.Domain;
using DevHangar.Core.Tests.Fakes;
using Microsoft.Extensions.Time.Testing;

namespace DevHangar.Core.Tests.Credentials;

public class CredentialServiceTests
{
    private readonly FakeCredentialStore _credentials = new();
    private readonly FakeWorkspaceStore _workspaces = new();
    private readonly CredentialService _service;

    public CredentialServiceTests()
    {
        _service = new CredentialService(_credentials, _workspaces, new ReversingSecretProtector(), new FakeTimeProvider());
    }

    [Fact]
    public async Task Create_StoresTheTokenOnlyInProtectedForm()
    {
        var command = new CreateCredentialCommand("GitHub", "GitHub.com", "bot", "ghp_secret");

        var credential = await _service.CreateAsync(command, CancellationToken.None);

        Assert.Equal("github.com", credential.Host);
        Assert.NotNull(credential.EncryptedSecret);
        Assert.DoesNotContain("ghp_secret", credential.EncryptedSecret, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("", "token")]
    [InlineData("https://github.com", "token")]
    [InlineData("github.com", "  ")]
    public async Task Create_WithBadHostOrEmptyToken_ThrowsInvalid(string host, string token)
    {
        var command = new CreateCredentialCommand("x", host, null, token);

        var exception = await Assert.ThrowsAsync<DevHangarException>(() => _service.CreateAsync(command, CancellationToken.None));

        Assert.Equal(DevHangarErrorKind.Invalid, exception.Kind);
    }

    [Fact]
    public async Task Delete_WhenAWorkspaceUsesTheCredential_ThrowsConflict()
    {
        var credential = await _service.CreateAsync(new CreateCredentialCommand("x", "github.com", null, "t"), CancellationToken.None);
        _workspaces.Add(new Workspace { Slug = "w", CredentialId = credential.Id });

        var exception = await Assert.ThrowsAsync<DevHangarException>(() => _service.DeleteAsync(credential.Id, CancellationToken.None));

        Assert.Equal(DevHangarErrorKind.Conflict, exception.Kind);
    }

    [Fact]
    public async Task Delete_WhenUnused_RemovesIt()
    {
        var credential = await _service.CreateAsync(new CreateCredentialCommand("x", "github.com", null, "t"), CancellationToken.None);

        await _service.DeleteAsync(credential.Id, CancellationToken.None);

        Assert.Empty(_credentials.Items);
    }
}
