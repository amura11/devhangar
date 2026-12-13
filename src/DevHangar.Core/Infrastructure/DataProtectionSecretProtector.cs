using DevHangar.Core.Abstractions;
using Microsoft.AspNetCore.DataProtection;

namespace DevHangar.Core.Infrastructure;

/// <summary>
/// Encrypts with ASP.NET Core Data Protection. The keys persist in DATA_DIR/keys so tokens survive restarts.
/// </summary>
public sealed class DataProtectionSecretProtector(IDataProtectionProvider provider) : ISecretProtector
{
    private readonly IDataProtector _protector = provider.CreateProtector("DevHangar.GitCredentials");

    public string Protect(string plainText)
    {
        return _protector.Protect(plainText);
    }

    public string Unprotect(string protectedText)
    {
        return _protector.Unprotect(protectedText);
    }
}
