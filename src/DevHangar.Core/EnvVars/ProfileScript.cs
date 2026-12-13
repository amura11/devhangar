using System.Text;

namespace DevHangar.Core.EnvVars;

/// <summary>
/// Builds the shell script that makes variables visible to login shells inside the container. VS Code and SSH sessions
/// pick it up through their login-shell environment probe, which docker exec and the devcontainer CLI flags alone would miss.
/// </summary>
public static class ProfileScript
{
    public const string Path = "/etc/profile.d/devhangar-env.sh";

    public static string Build(IReadOnlyDictionary<string, string> variables)
    {
        var script = new StringBuilder();
        script.Append("# Written by DevHangar. Change variables in the DevHangar UI; edits here are overwritten.\n");

        foreach (var variable in variables.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            if (!EnvVarRules.IsValidName(variable.Key))
            {
                throw new ArgumentException($"'{variable.Key}' is not a valid variable name.", nameof(variables));
            }

            script.Append("export ").Append(variable.Key).Append('=').Append(Quote(variable.Value)).Append('\n');
        }

        return script.ToString();
    }

    /// <summary>
    /// Single quotes, so the shell takes the value literally, including $, backticks and newlines.
    /// </summary>
    public static string Quote(string value)
    {
        return "'" + value.Replace("'", "'\\''", StringComparison.Ordinal) + "'";
    }
}
