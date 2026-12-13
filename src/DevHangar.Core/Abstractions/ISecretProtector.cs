namespace DevHangar.Core.Abstractions;

/// <summary>
/// Encrypts secrets for storage (ASP.NET Core Data Protection, design §7.2).
/// </summary>
public interface ISecretProtector
{
    string Protect(string plainText);

    string Unprotect(string protectedText);
}
