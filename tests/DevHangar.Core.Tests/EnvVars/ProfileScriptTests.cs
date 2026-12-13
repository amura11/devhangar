using DevHangar.Core.EnvVars;

namespace DevHangar.Core.Tests.EnvVars;

public class ProfileScriptTests
{
    [Fact]
    public void Build_ExportsEveryVariableSortedByName()
    {
        var script = ProfileScript.Build(new Dictionary<string, string> { ["B"] = "2", ["A"] = "1" });

        Assert.EndsWith("export A='1'\nexport B='2'\n", script, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("plain", "'plain'")]
    [InlineData("it's", "'it'\\''s'")]
    [InlineData("$HOME `id` $(id)", "'$HOME `id` $(id)'")]
    [InlineData("two\nlines", "'two\nlines'")]
    public void Quote_MakesTheShellTakeTheValueLiterally(string value, string expected)
    {
        Assert.Equal(expected, ProfileScript.Quote(value));
    }

    [Fact]
    public void Build_RejectsANameThatCouldInjectCode()
    {
        var hostile = new Dictionary<string, string> { ["A=1; rm -rf /; B"] = "x" };

        Assert.Throws<ArgumentException>(() => ProfileScript.Build(hostile));
    }
}
