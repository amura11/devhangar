using System.Text.RegularExpressions;

namespace DevHangar.Core.EnvVars;

public static partial class EnvVarRules
{
    public const int MaxNameLength = 128;
    public const int MaxValueLength = 32 * 1024;

    public static bool IsValidName(string? name)
    {
        return !string.IsNullOrEmpty(name) && name.Length <= MaxNameLength && ValidName().IsMatch(name);
    }

    public static bool IsValidValue(string value)
    {
        return value.Length <= MaxValueLength && !value.Contains('\0', StringComparison.Ordinal);
    }

    [GeneratedRegex("^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex ValidName();
}
