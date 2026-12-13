namespace DevHangar.Updater.Tests;

public class UpdateArgumentsTests
{
    [Fact]
    public void Parse_ReadsAllOptions()
    {
        var arguments = UpdateArguments.Parse(["--container", "dh", "--image", "img:1", "--result", "/r.json", "--baked-dir", "/b", "--health-timeout", "30"]);

        Assert.Equal(new UpdateArguments("dh", "img:1", "/r.json", "/b", TimeSpan.FromSeconds(30)), arguments);
    }

    [Fact]
    public void Parse_WithoutAContainer_Throws()
    {
        Assert.Throws<ArgumentException>(() => UpdateArguments.Parse(["--image", "img"]));
    }

    [Fact]
    public void Parse_WithAnUnknownOption_Throws()
    {
        Assert.Throws<ArgumentException>(() => UpdateArguments.Parse(["--container", "dh", "--force", "yes"]));
    }
}
