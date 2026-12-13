using DevHangar.Core;
using DevHangar.Core.Abstractions;
using DevHangar.Core.Infrastructure;

namespace DevHangar.Integration.Tests;

public sealed class KnownHostsFileTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"devhangar-hosts-{Guid.NewGuid():N}");

    [Fact]
    public async Task IsTrusted_ForAnUnknownHost_IsFalse()
    {
        using var knownHosts = CreateKnownHosts();

        var trusted = await knownHosts.IsTrustedAsync("example.test", 22, CancellationToken.None);

        Assert.False(trusted);
    }

    [Fact]
    public async Task Add_ThenIsTrusted_RecognizesTheHostOnItsPort()
    {
        using var knownHosts = CreateKnownHosts();
        var publicKey = await GenerateHostPublicKeyAsync();
        var key = new HostKey("ssh-ed25519", "SHA256:test", $"[example.test]:2222 {publicKey}");

        await knownHosts.AddAsync([key], CancellationToken.None);

        Assert.True(await knownHosts.IsTrustedAsync("example.test", 2222, CancellationToken.None));
        Assert.False(await knownHosts.IsTrustedAsync("example.test", 22, CancellationToken.None));
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private KnownHostsFile CreateKnownHosts()
    {
        return new KnownHostsFile(new ProcessRunner(), new DevHangarOptions { DataDir = _root });
    }

    private async Task<string> GenerateHostPublicKeyAsync()
    {
        Directory.CreateDirectory(_root);
        var keyPath = Path.Combine(_root, "hostkey");
        var request = new ProcessRequest("ssh-keygen", ["-q", "-t", "ed25519", "-N", "", "-f", keyPath]);
        await new ProcessRunner().RunAsync(request, new CollectingLogSink(), CancellationToken.None);

        var line = await File.ReadAllTextAsync(keyPath + ".pub");
        var parts = line.Split(' ');

        return $"{parts[0]} {parts[1]}";
    }
}
