using DevHangar.Core.Ssh;

namespace DevHangar.Core.Tests.Ssh;

public class AuthorizedKeyParserTests
{
    // A well-formed ed25519 public key line. The key material is made up, which is all the parser looks at.
    public const string ValidKey = "ssh-ed25519 AAAAC3NzaC1lZDI1NTE5AAAAIOMqqnkVzrm0SsZeWAKH7ZNdSTKwBsRMYKeb6DLNaP8Y laptop";

    [Fact]
    public void TryParse_WithAValidKey_ReadsTypeLabelAndFingerprint()
    {
        var parsed = AuthorizedKeyParser.TryParse(ValidKey, out var key);

        Assert.True(parsed);
        Assert.Equal("ssh-ed25519", key.Type);
        Assert.Equal("laptop", key.Label);
        Assert.StartsWith("SHA256:", key.Fingerprint, StringComparison.Ordinal);
        Assert.Equal(16, key.Id.Length);
    }

    [Fact]
    public void TryParse_WithNoComment_HasAnEmptyLabel()
    {
        var withoutComment = ValidKey[..ValidKey.LastIndexOf(' ')];

        var parsed = AuthorizedKeyParser.TryParse(withoutComment, out var key);

        Assert.True(parsed);
        Assert.Equal("", key.Label);
        Assert.Equal(withoutComment, key.Line);
    }

    [Fact]
    public void TryParse_KeepsAMultiWordLabel()
    {
        var parsed = AuthorizedKeyParser.TryParse(ValidKey.Replace("laptop", "work laptop 2", StringComparison.Ordinal), out var key);

        Assert.True(parsed);
        Assert.Equal("work laptop 2", key.Label);
    }

    [Fact]
    public void TryParse_GivesTheSameIdForTheSameKeyWhateverItsLabel()
    {
        var firstParsed = AuthorizedKeyParser.TryParse(ValidKey, out var first);
        var secondParsed = AuthorizedKeyParser.TryParse(ValidKey.Replace("laptop", "renamed", StringComparison.Ordinal), out var second);

        Assert.True(firstParsed);
        Assert.True(secondParsed);
        Assert.Equal(first.Id, second.Id);
        Assert.Equal(first.Fingerprint, second.Fingerprint);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not a key")]
    [InlineData("ssh-ed25519")]
    [InlineData("ssh-ed25519 !!!notbase64!!!")]
    [InlineData("ssh-rsa AAAAC3NzaC1lZDI1NTE5AAAAIOMqqnkVzrm0SsZeWAKH7ZNdSTKwBsRMYKeb6DLNaP8Y")]
    [InlineData("-----BEGIN OPENSSH PRIVATE KEY-----")]
    public void TryParse_WithSomethingElse_IsFalse(string text)
    {
        Assert.False(AuthorizedKeyParser.TryParse(text, out _));
    }
}
