using DevHangar.Core.Tests.Fakes;
using DevHangar.Core.Workspaces;

namespace DevHangar.Core.Tests.Workspaces;

public class ConfigValidatorTests
{
    [Fact]
    public async Task EnsureValid_WithCommentsAndTrailingCommas_Passes()
    {
        var content = "{\n  // base image\n  \"image\": \"alpine\",\n}";

        await ConfigValidator.EnsureValidAsync(new FakeDevcontainerCli(), content, CancellationToken.None);
    }

    [Theory]
    [InlineData("{ \"image\": 5 ")]
    [InlineData("[]")]
    [InlineData("   ")]
    public async Task EnsureValid_WithBrokenOrNonObjectContent_ThrowsInvalid(string content)
    {
        var exception = await Assert.ThrowsAsync<DevHangarException>(
            () => ConfigValidator.EnsureValidAsync(new FakeDevcontainerCli(), content, CancellationToken.None));

        Assert.Equal(DevHangarErrorKind.Invalid, exception.Kind);
    }
}
