using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Tests.Fakes;

/// <summary>
/// A reversible stand-in for encryption, so tests can tell that a secret was transformed before storage.
/// </summary>
public sealed class ReversingSecretProtector : ISecretProtector
{
    public string Protect(string plainText)
    {
        return "protected:" + new string(plainText.Reverse().ToArray());
    }

    public string Unprotect(string protectedText)
    {
        return new string(protectedText["protected:".Length..].Reverse().ToArray());
    }
}
