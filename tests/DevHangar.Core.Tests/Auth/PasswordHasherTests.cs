using DevHangar.Core.Auth;

namespace DevHangar.Core.Tests.Auth;

public class PasswordHasherTests
{
    [Fact]
    public void Verify_WithTheSamePassword_IsTrue()
    {
        var hash = PasswordHasher.Hash("correct horse");

        Assert.True(PasswordHasher.Verify("correct horse", hash));
    }

    [Fact]
    public void Verify_WithAnotherPassword_IsFalse()
    {
        var hash = PasswordHasher.Hash("correct horse");

        Assert.False(PasswordHasher.Verify("battery staple", hash));
    }

    [Fact]
    public void Hash_OfTheSamePasswordTwice_DiffersBecauseOfTheSalt()
    {
        Assert.NotEqual(PasswordHasher.Hash("same"), PasswordHasher.Hash("same"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("plain text")]
    [InlineData("pbkdf2-sha256$x$y$z")]
    public void Verify_WithAMalformedHash_IsFalse(string stored)
    {
        Assert.False(PasswordHasher.Verify("anything", stored));
    }
}
