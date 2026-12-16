using DevHangar.Core.Credentials;
using DevHangar.Core.Domain;
using DevHangar.Core.Tests.Fakes;
using Microsoft.Extensions.Time.Testing;

namespace DevHangar.Core.Tests.Credentials;

public class CredentialServiceTests
{
    private readonly FakeCredentialStore _credentials = new();
    private readonly FakeWorkspaceStore _workspaces = new();
    private readonly FakeSshKeyTool _sshKeys = new();
    private readonly CredentialService _service;

    public CredentialServiceTests()
    {
        _service = new CredentialService(_credentials, _workspaces, new ReversingSecretProtector(), _sshKeys, new FakeTimeProvider());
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

    [Fact]
    public async Task Create_SshKeyWithoutAKey_GeneratesOneAndKeepsThePrivateHalfProtected()
    {
        var command = new CreateCredentialCommand("Laptop", "github.com", null, "", CredentialKind.SshKey);

        var credential = await _service.CreateAsync(command, CancellationToken.None);

        Assert.Equal(CredentialKind.SshKey, credential.Kind);
        Assert.Equal("ssh-ed25519 AAAA generated", credential.PublicKey);
        Assert.Equal("devhangar:Laptop", _sshKeys.LastComment);
        Assert.NotNull(credential.EncryptedSecret);
        Assert.DoesNotContain("PRIVATE-GENERATED", credential.EncryptedSecret, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Create_SshKeyWithAnImportedKey_DerivesThePublicKey()
    {
        var command = new CreateCredentialCommand("Old key", "github.com", null, "", CredentialKind.SshKey, "-----BEGIN OPENSSH PRIVATE KEY-----");

        var credential = await _service.CreateAsync(command, CancellationToken.None);

        Assert.Equal("ssh-ed25519 AAAA derived", credential.PublicKey);
        Assert.Null(_sshKeys.LastComment);
    }

    [Fact]
    public async Task Create_SshKeyThatCannotBeUsed_ThrowsInvalidAndStoresNothing()
    {
        _sshKeys.RejectKeys = true;
        var command = new CreateCredentialCommand("Bad", "github.com", null, "", CredentialKind.SshKey, "garbage");

        var exception = await Assert.ThrowsAsync<DevHangarException>(() => _service.CreateAsync(command, CancellationToken.None));

        Assert.Equal(DevHangarErrorKind.Invalid, exception.Kind);
        Assert.Empty(await _service.ListAsync(CancellationToken.None));
    }

    [Fact]
    public async Task Create_WithTheAgentKind_IsRefused()
    {
        var command = new CreateCredentialCommand("x", "github.com", null, "t", CredentialKind.SshAgent);

        var exception = await Assert.ThrowsAsync<DevHangarException>(() => _service.CreateAsync(command, CancellationToken.None));

        Assert.Equal(DevHangarErrorKind.Invalid, exception.Kind);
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
