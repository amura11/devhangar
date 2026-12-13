using DevHangar.Core.Abstractions;
using DevHangar.Core.Infrastructure;

namespace DevHangar.Integration.Tests;

public sealed class AskPassScriptTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"devhangar-askpass-{Guid.NewGuid():N}");

    [Fact]
    public async Task Script_AnswersUsernameAndPasswordPromptsFromTheEnvironment()
    {
        using var script = AskPassScript.Create(_root);
        var environment = new Dictionary<string, string>
        {
            [AskPassScript.UsernameVariable] = "bot",
            [AskPassScript.TokenVariable] = "s3cret",
        };

        var username = await AskAsync(script, "Username for 'https://github.com': ", environment);
        var password = await AskAsync(script, "Password for 'https://bot@github.com': ", environment);

        Assert.Equal("bot", username);
        Assert.Equal("s3cret", password);
    }

    [Fact]
    public async Task Script_NeverContainsTheToken()
    {
        using var script = AskPassScript.Create(_root);

        var text = await File.ReadAllTextAsync(script.Path);

        Assert.DoesNotContain("s3cret", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Dispose_DeletesTheScript()
    {
        var script = AskPassScript.Create(_root);

        script.Dispose();

        Assert.False(File.Exists(script.Path));
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private static async Task<string> AskAsync(AskPassScript script, string prompt, Dictionary<string, string> environment)
    {
        var request = new ProcessRequest(script.Path, [prompt], Environment: environment);
        var result = await new ProcessRunner().RunAsync(request, new CollectingLogSink(), CancellationToken.None);

        return result.Stdout.Trim();
    }
}
