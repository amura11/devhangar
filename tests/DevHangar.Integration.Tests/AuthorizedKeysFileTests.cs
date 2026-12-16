using DevHangar.Core;
using DevHangar.Core.Infrastructure;
using DevHangar.Core.Ssh;

namespace DevHangar.Integration.Tests;

public sealed class AuthorizedKeysFileTests : IDisposable
{
    private const string FirstKey = "ssh-ed25519 AAAAC3NzaC1lZDI1NTE5AAAAIOMqqnkVzrm0SsZeWAKH7ZNdSTKwBsRMYKeb6DLNaP8Y laptop";
    private const string SecondKey = "ssh-ed25519 AAAAC3NzaC1lZDI1NTE5AAAAIOMqqnkVzrm0SsZeWAKH7ZNdSTKwBsRMYKeb6DLNaP8Z phone";

    private readonly string _root = Path.Combine(Path.GetTempPath(), $"devhangar-keys-{Guid.NewGuid():N}");
    private readonly AuthorizedKeysFile _file;

    public AuthorizedKeysFileTests()
    {
        _file = new AuthorizedKeysFile(new DevHangarOptions { DataDir = _root });
    }

    public void Dispose()
    {
        _file.Dispose();

        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private static AuthorizedKey Parse(string line)
    {
        var parsed = AuthorizedKeyParser.TryParse(line, out var key);
        Assert.True(parsed);

        return key;
    }

    [Fact]
    public async Task List_WithNoFile_IsEmpty()
    {
        var keys = await _file.ListAsync(CancellationToken.None);

        Assert.Empty(keys);
    }

    [Fact]
    public async Task Add_WritesTheKeyAsALineThatSshdCanRead()
    {
        var key = Parse(FirstKey);

        await _file.AddAsync(key, CancellationToken.None);

        var text = await File.ReadAllTextAsync(Path.Combine(_root, "ssh", "authorized_keys"));
        Assert.Equal(FirstKey + "\n", text);
    }

    [Fact]
    public async Task Remove_DeletesOnlyThatKey()
    {
        var first = Parse(FirstKey);
        var second = Parse(SecondKey);
        await _file.AddAsync(first, CancellationToken.None);
        await _file.AddAsync(second, CancellationToken.None);

        var removed = await _file.RemoveAsync(first.Id, CancellationToken.None);

        var remaining = await _file.ListAsync(CancellationToken.None);
        Assert.True(removed);
        Assert.Equal([second.Id], remaining.Select(key => key.Id));
    }

    [Fact]
    public async Task Remove_OfAnUnknownId_ReturnsFalse()
    {
        var removed = await _file.RemoveAsync("nothing", CancellationToken.None);

        Assert.False(removed);
    }

    [Fact]
    public async Task List_IgnoresCommentsAndBlankLinesAddedByHand()
    {
        Directory.CreateDirectory(Path.Combine(_root, "ssh"));
        await File.WriteAllTextAsync(Path.Combine(_root, "ssh", "authorized_keys"), $"# my keys\n\n{FirstKey}\n");

        var keys = await _file.ListAsync(CancellationToken.None);

        Assert.Single(keys);
    }
}
