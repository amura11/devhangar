using DevHangar.Core.Ssh;
using DevHangar.Core.Tests.Fakes;

namespace DevHangar.Core.Tests.Ssh;

public class SshServerServiceTests
{
    private readonly FakeAuthorizedKeys _keys = new();
    private readonly FakeSshKeyTool _keyTool = new();
    private readonly SshServerService _service;

    public SshServerServiceTests()
    {
        var options = new DevHangarOptions { DataDir = "/data", SshPort = 2222 };
        _service = new SshServerService(options, _keys, _keyTool, new SshServerStatus());
    }

    [Fact]
    public async Task AddKey_WithAValidKey_AuthorizesIt()
    {
        var key = await _service.AddKeyAsync("", AuthorizedKeyParserTests.ValidKey, CancellationToken.None);

        Assert.Single(_keys.Keys);
        Assert.Equal("laptop", key.Label);
    }

    [Fact]
    public async Task AddKey_WithALabel_ReplacesTheKeysOwnComment()
    {
        var key = await _service.AddKeyAsync("Work PC", AuthorizedKeyParserTests.ValidKey, CancellationToken.None);

        Assert.Equal("Work PC", key.Label);
        Assert.EndsWith(" Work PC", key.Line, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AddKey_WithSomethingThatIsNotAKey_ThrowsInvalid()
    {
        var failure = await Assert.ThrowsAsync<DevHangarException>(() => _service.AddKeyAsync("x", "hello", CancellationToken.None));

        Assert.Equal(DevHangarErrorKind.Invalid, failure.Kind);
        Assert.Empty(_keys.Keys);
    }

    [Fact]
    public async Task AddKey_TwiceWithTheSameKey_ThrowsConflict()
    {
        await _service.AddKeyAsync("one", AuthorizedKeyParserTests.ValidKey, CancellationToken.None);

        var failure = await Assert.ThrowsAsync<DevHangarException>(
            () => _service.AddKeyAsync("two", AuthorizedKeyParserTests.ValidKey, CancellationToken.None));

        Assert.Equal(DevHangarErrorKind.Conflict, failure.Kind);
    }

    [Fact]
    public async Task GenerateKey_AuthorizesThePublicHalfAndReturnsThePrivateHalfOnce()
    {
        _keyTool.PublicKeyToGenerate = AuthorizedKeyParserTests.ValidKey;

        var generated = await _service.GenerateKeyAsync("Laptop", CancellationToken.None);

        Assert.Equal("PRIVATE-GENERATED", generated.PrivateKey);
        Assert.Single(_keys.Keys);
        Assert.Equal("Laptop", _keys.Keys[0].Label);
    }

    [Fact]
    public async Task RemoveKey_WhenItIsNotThere_ThrowsNotFound()
    {
        var failure = await Assert.ThrowsAsync<DevHangarException>(() => _service.RemoveKeyAsync("nothing", CancellationToken.None));

        Assert.Equal(DevHangarErrorKind.NotFound, failure.Kind);
    }

    [Fact]
    public async Task GetInfo_ReportsThePortAndWhetherItIsEnabled()
    {
        var info = await _service.GetInfoAsync(CancellationToken.None);

        Assert.True(info.Enabled);
        Assert.Equal(2222, info.Port);
        Assert.Equal("devhangar", info.DefaultAlias);
    }
}
