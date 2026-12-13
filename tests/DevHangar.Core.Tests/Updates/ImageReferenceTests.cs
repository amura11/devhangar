using DevHangar.Core.Updates;

namespace DevHangar.Core.Tests.Updates;

public class ImageReferenceTests
{
    [Theory]
    [InlineData("ghcr.io/owner/devhangar:1.2", "ghcr.io", "owner/devhangar", "1.2")]
    [InlineData("ghcr.io/owner/devhangar", "ghcr.io", "owner/devhangar", "latest")]
    [InlineData("nginx", "docker.io", "library/nginx", "latest")]
    [InlineData("someone/tool:beta", "docker.io", "someone/tool", "beta")]
    [InlineData("localhost:5000/team/app:dev", "localhost:5000", "team/app", "dev")]
    public void Parse_SplitsRegistryRepositoryAndTag(string text, string registry, string repository, string tag)
    {
        var parsed = ImageReference.Parse(text);

        Assert.Equal(new ImageReference(registry, repository, tag), parsed);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ghcr.io/o/app@sha256:abc")]
    public void Parse_WithNothingToFollow_ReturnsNull(string text)
    {
        Assert.Null(ImageReference.Parse(text));
    }

    [Fact]
    public void WithRepositorySuffix_KeepsRegistryAndTag()
    {
        var updater = ImageReference.Parse("ghcr.io/o/devhangar:1.0")?.WithRepositorySuffix("-updater");

        Assert.Equal("ghcr.io/o/devhangar-updater:1.0", updater?.ToString());
    }
}
