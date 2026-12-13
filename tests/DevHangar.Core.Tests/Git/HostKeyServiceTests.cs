using DevHangar.Core.Abstractions;
using DevHangar.Core.Git;
using DevHangar.Core.Tests.Fakes;

namespace DevHangar.Core.Tests.Git;

public class HostKeyServiceTests
{
    private readonly FakeKnownHosts _knownHosts = new();
    private readonly HostKeyService _service;

    public HostKeyServiceTests()
    {
        _service = new HostKeyService(_knownHosts);
    }

    [Fact]
    public async Task Check_ForHttpsRemote_NeedsNoHostKey()
    {
        var check = await _service.CheckAsync("https://github.com/o/r", CancellationToken.None);

        Assert.False(check.UsesSsh);
        Assert.True(check.IsTrusted);
    }

    [Fact]
    public async Task Check_ForUnknownSshHost_ReturnsFingerprintsToConfirm()
    {
        var check = await _service.CheckAsync("git@example.com:o/r.git", CancellationToken.None);

        Assert.False(check.IsTrusted);
        Assert.Equal("SHA256:aaa", check.Keys.Single().Fingerprint);
    }

    [Fact]
    public async Task Check_ForKnownSshHost_IsTrustedWithoutScanning()
    {
        _knownHosts.Trusted = true;

        var check = await _service.CheckAsync("git@example.com:o/r.git", CancellationToken.None);

        Assert.True(check.IsTrusted);
        Assert.Empty(check.Keys);
    }

    [Fact]
    public async Task Trust_WithMatchingFingerprints_StoresTheKeys()
    {
        await _service.TrustAsync("git@example.com:o/r.git", ["SHA256:aaa"], CancellationToken.None);

        Assert.Single(_knownHosts.Added);
    }

    [Fact]
    public async Task Trust_WhenTheHostKeyChangedSinceReview_ThrowsConflictAndStoresNothing()
    {
        var exception = await Assert.ThrowsAsync<DevHangarException>(
            () => _service.TrustAsync("git@example.com:o/r.git", ["SHA256:other"], CancellationToken.None));

        Assert.Equal(DevHangarErrorKind.Conflict, exception.Kind);
        Assert.Empty(_knownHosts.Added);
    }
}
