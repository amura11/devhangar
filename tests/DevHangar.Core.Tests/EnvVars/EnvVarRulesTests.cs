using DevHangar.Core.EnvVars;

namespace DevHangar.Core.Tests.EnvVars;

public class EnvVarRulesTests
{
    [Theory]
    [InlineData("CLAUDE_CODE_OAUTH_TOKEN", true)]
    [InlineData("_private", true)]
    [InlineData("a1", true)]
    [InlineData("1A", false)]
    [InlineData("HAS SPACE", false)]
    [InlineData("A-B", false)]
    [InlineData("A=B", false)]
    [InlineData("", false)]
    public void IsValidName_FollowsShellVariableRules(string name, bool expected)
    {
        Assert.Equal(expected, EnvVarRules.IsValidName(name));
    }

    [Fact]
    public void IsValidValue_RejectsNullCharactersAndHugeValues()
    {
        Assert.True(EnvVarRules.IsValidValue("line1\nline2"));
        Assert.False(EnvVarRules.IsValidValue("a\0b"));
        Assert.False(EnvVarRules.IsValidValue(new string('x', EnvVarRules.MaxValueLength + 1)));
    }
}
