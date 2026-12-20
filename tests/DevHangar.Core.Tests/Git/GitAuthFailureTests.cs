using DevHangar.Core.Abstractions;
using DevHangar.Core.Git;

namespace DevHangar.Core.Tests.Git;

public class GitAuthFailureTests
{
    private static readonly GitAuth Token = new("andrew", "secret");
    private static readonly GitAuth SshKey = new("git", "", "-----BEGIN OPENSSH PRIVATE KEY-----");

    [Theory]
    [InlineData("fatal: could not read Username for 'https://git.example.com': terminal prompts disabled", GitAuthFailureKind.HttpLoginRequired)]
    [InlineData("fatal: could not read Password for 'https://andrew@git.example.com': terminal prompts disabled", GitAuthFailureKind.HttpLoginRequired)]
    [InlineData("fatal: Authentication failed for 'https://git.example.com/owner/repo/'", GitAuthFailureKind.HttpLoginRejected)]
    [InlineData("git@github.com: Permission denied (publickey).", GitAuthFailureKind.SshKeyRejected)]
    [InlineData("Receiving objects:  42% (21/50)", GitAuthFailureKind.None)]
    [InlineData("fatal: repository '/srv/missing' does not exist", GitAuthFailureKind.None)]
    public void Detect_RecognisesAuthFailureLines(string line, GitAuthFailureKind expected)
    {
        var kind = GitAuthFailure.Detect(line);

        Assert.Equal(expected, kind);
    }

    [Fact]
    public void Hint_WhenLoginRequiredWithoutCredential_SuggestsAddingAToken()
    {
        var hint = GitAuthFailure.Hint(GitAuthFailureKind.HttpLoginRequired, null);

        Assert.NotNull(hint);
        Assert.Contains("token credential", hint, StringComparison.Ordinal);
    }

    [Fact]
    public void Hint_WhenLoginRequiredWithSshKey_SaysTheKeyNeedsAnSshUrl()
    {
        var hint = GitAuthFailure.Hint(GitAuthFailureKind.HttpLoginRequired, SshKey);

        Assert.NotNull(hint);
        Assert.Contains("SSH URL", hint, StringComparison.Ordinal);
    }

    [Fact]
    public void Hint_WhenLoginRejected_SaysTheCredentialWasRejected()
    {
        var hint = GitAuthFailure.Hint(GitAuthFailureKind.HttpLoginRejected, Token);

        Assert.NotNull(hint);
        Assert.Contains("rejected the credential", hint, StringComparison.Ordinal);
    }

    [Fact]
    public void Hint_WhenSshKeyRejectedWithKey_SuggestsAddingThePublicKey()
    {
        var hint = GitAuthFailure.Hint(GitAuthFailureKind.SshKeyRejected, SshKey);

        Assert.NotNull(hint);
        Assert.Contains("public key", hint, StringComparison.Ordinal);
    }

    [Fact]
    public void Hint_WhenSshKeyRejectedWithToken_SaysTheTokenNeedsAnHttpsUrl()
    {
        var hint = GitAuthFailure.Hint(GitAuthFailureKind.SshKeyRejected, Token);

        Assert.NotNull(hint);
        Assert.Contains("HTTPS URL", hint, StringComparison.Ordinal);
    }

    [Fact]
    public void Hint_WhenSshKeyRejectedWithoutCredential_SuggestsAddingAKey()
    {
        var hint = GitAuthFailure.Hint(GitAuthFailureKind.SshKeyRejected, null);

        Assert.NotNull(hint);
        Assert.Contains("SSH key credential", hint, StringComparison.Ordinal);
    }

    [Fact]
    public void Hint_WithoutAuthFailure_ReturnsNull()
    {
        var hint = GitAuthFailure.Hint(GitAuthFailureKind.None, null);

        Assert.Null(hint);
    }
}
