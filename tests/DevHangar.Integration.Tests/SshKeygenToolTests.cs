using DevHangar.Core;
using DevHangar.Core.Infrastructure;

namespace DevHangar.Integration.Tests;

public sealed class SshKeygenToolTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"devhangar-keygen-{Guid.NewGuid():N}");
    private readonly SshKeygenTool _tool;

    public SshKeygenToolTests()
    {
        Directory.CreateDirectory(_root);
        _tool = new SshKeygenTool(new ProcessRunner(), new DevHangarOptions { DataDir = _root });
    }

    public void Dispose()
    {
        Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public async Task Generate_MakesAnEd25519KeyWhosePublicHalfMatches()
    {
        var pair = await _tool.GenerateAsync("devhangar:test", CancellationToken.None);

        var derived = await _tool.DerivePublicKeyAsync(pair.PrivateKey, CancellationToken.None);

        Assert.StartsWith("ssh-ed25519 ", pair.PublicKey, StringComparison.Ordinal);
        Assert.Contains("BEGIN OPENSSH PRIVATE KEY", pair.PrivateKey, StringComparison.Ordinal);
        Assert.StartsWith(pair.PublicKey.Split(' ')[1], derived.Split(' ')[1], StringComparison.Ordinal);
    }

    [Fact]
    public async Task Derive_WithTextThatIsNotAKey_ThrowsInvalid()
    {
        var exception = await Assert.ThrowsAsync<DevHangarException>(() => _tool.DerivePublicKeyAsync("not a key", CancellationToken.None));

        Assert.Equal(DevHangarErrorKind.Invalid, exception.Kind);
    }

    [Fact]
    public async Task Generate_LeavesNoKeyFilesBehind()
    {
        await _tool.GenerateAsync("devhangar:test", CancellationToken.None);

        var leftovers = Directory.GetFileSystemEntries(Path.Combine(_root, "tmp"));

        Assert.Empty(leftovers);
    }
}
