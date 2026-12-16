using System.Globalization;
using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;

namespace DevHangar.Core.Auth;

/// <summary>
/// Signed, expiring session tokens. They carry a stamp that changes with the password, so changing or resetting
/// the password signs everyone out. They are stateless, so a restart or an update does not.
/// </summary>
public sealed class SessionTokens(IDataProtectionProvider provider, TimeProvider timeProvider)
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(30);

    private readonly IDataProtector _protector = provider.CreateProtector("DevHangar.Session");

    public string Create(string stamp)
    {
        var expires = timeProvider.GetUtcNow().Add(Lifetime).ToUnixTimeSeconds();
        var payload = string.Create(CultureInfo.InvariantCulture, $"{expires}|{stamp}");

        return _protector.Protect(payload);
    }

    public bool IsValid(string? token, string stamp)
    {
        if (string.IsNullOrEmpty(token))
        {
            return false;
        }

        string payload;

        try
        {
            payload = _protector.Unprotect(token);
        }
        catch (CryptographicException)
        {
            return false;
        }

        var parts = payload.Split('|', 2);

        if (parts.Length != 2 || !long.TryParse(parts[0], CultureInfo.InvariantCulture, out var expires))
        {
            return false;
        }

        var now = timeProvider.GetUtcNow().ToUnixTimeSeconds();

        return now < expires && string.Equals(parts[1], stamp, StringComparison.Ordinal);
    }
}
