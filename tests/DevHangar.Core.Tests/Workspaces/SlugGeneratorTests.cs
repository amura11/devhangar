using DevHangar.Core.Workspaces;

namespace DevHangar.Core.Tests.Workspaces;

public class SlugGeneratorTests
{
    [Theory]
    [InlineData("git@github.com:amura11/open-dance-pad.git", "amura11-open-dance-pad")]
    [InlineData("https://github.com/Amura11/Open-Dance-Pad", "amura11-open-dance-pad")]
    [InlineData("https://github.com/owner/repo/", "owner-repo")]
    public void FromRepoUrl_WithCommonRemoteFormats_ReturnsOwnerAndRepo(string repoUrl, string expected)
    {
        var slug = SlugGenerator.FromRepoUrl(repoUrl);

        Assert.Equal(expected, slug);
    }

    [Theory]
    [InlineData("My  Cool_Project!", "my-cool-project")]
    [InlineData("---", "workspace")]
    public void Normalize_WithMessyInput_ReturnsDockerFriendlySlug(string input, string expected)
    {
        var slug = SlugGenerator.Normalize(input);

        Assert.Equal(expected, slug);
    }

    [Fact]
    public void Normalize_WithVeryLongInput_TruncatesToSixtyCharacters()
    {
        var slug = SlugGenerator.Normalize(new string('a', 100));

        Assert.Equal(60, slug.Length);
    }
}
