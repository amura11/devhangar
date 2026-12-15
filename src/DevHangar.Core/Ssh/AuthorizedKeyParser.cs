using System.Security.Cryptography;
using System.Text;

namespace DevHangar.Core.Ssh;

/// <summary>
/// Reads public key lines ("type base64 comment") without calling any tool, so a bad paste is caught right away.
/// </summary>
public static class AuthorizedKeyParser
{
    private static readonly string[] KeyTypePrefixes =
    [
        "ssh-ed25519",
        "ssh-rsa",
        "ecdsa-sha2-",
        "sk-ssh-ed25519@openssh.com",
        "sk-ecdsa-sha2-",
    ];

    private const int IdLength = 16;

    public static bool TryParse(string? line, out AuthorizedKey key)
    {
        key = null!;

        var trimmed = line?.Trim() ?? "";
        var parts = trimmed.Split(' ', 3, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (parts.Length < 2 || !IsKnownType(parts[0]))
        {
            return false;
        }

        var blob = TryDecode(parts[1]);

        if (blob is null || !BlobStartsWithType(blob, parts[0]))
        {
            return false;
        }

        var label = parts.Length == 3 ? SingleLine(parts[2]) : "";
        var hash = SHA256.HashData(blob);
        var fingerprint = "SHA256:" + Convert.ToBase64String(hash).TrimEnd('=');
        var id = Convert.ToHexStringLower(hash)[..IdLength];
        var normalized = label.Length == 0 ? $"{parts[0]} {parts[1]}" : $"{parts[0]} {parts[1]} {label}";

        key = new AuthorizedKey(id, parts[0], fingerprint, label, normalized);

        return true;
    }

    private static bool IsKnownType(string type)
    {
        return KeyTypePrefixes.Any(prefix => type.StartsWith(prefix, StringComparison.Ordinal));
    }

    private static byte[]? TryDecode(string base64)
    {
        var buffer = new byte[base64.Length];

        if (!Convert.TryFromBase64String(base64, buffer, out var written))
        {
            return null;
        }

        return buffer[..written];
    }

    /// <summary>
    /// A public key blob begins with its own type name (a 4 byte length, then the text), which must match the line.
    /// </summary>
    private static bool BlobStartsWithType(byte[] blob, string type)
    {
        const int lengthBytes = 4;

        if (blob.Length < lengthBytes)
        {
            return false;
        }

        var length = (blob[0] << 24) | (blob[1] << 16) | (blob[2] << 8) | blob[3];

        if (length != type.Length || blob.Length < lengthBytes + length)
        {
            return false;
        }

        var embedded = Encoding.ASCII.GetString(blob, lengthBytes, length);

        return string.Equals(embedded, type, StringComparison.Ordinal);
    }

    private static string SingleLine(string text)
    {
        return string.Join(' ', text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)).Trim();
    }
}
