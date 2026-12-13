using System.Text;
using System.Text.Json;
using DevHangar.Core.Domain;

namespace DevHangar.Core.Workspaces;

/// <summary>
/// Builds the VS Code connection details from design §4.5 and §11. The nested attach URI format is still
/// to be confirmed by the Milestone 0 spike, so the CLI command and the manual steps are always provided too.
/// </summary>
public static class ConnectInfoBuilder
{
    public static ConnectInfo Build(Workspace workspace, string? sshHostAlias)
    {
        var containerName = workspace.ContainerName;

        if (workspace.Status != WorkspaceStatus.Running || containerName is null)
        {
            return new ConnectInfo(null, null, [], "The workspace must be running to connect.");
        }

        var manualSteps = BuildManualSteps(containerName);

        if (string.IsNullOrWhiteSpace(sshHostAlias))
        {
            return new ConnectInfo(null, null, manualSteps, "Set the SSH host alias in Settings to get a one-click link.");
        }

        var authority = BuildAuthority(containerName, sshHostAlias.Trim());
        var folder = workspace.RemoteWorkspaceFolder ?? "/";

        return new ConnectInfo(
            $"vscode://vscode-remote/{authority}{folder}",
            $"code --folder-uri \"vscode-remote://{authority}{folder}\"",
            manualSteps,
            null);
    }

    private static string BuildAuthority(string containerName, string sshHostAlias)
    {
        var payload = JsonSerializer.Serialize(new { containerName = "/" + containerName });
        var hex = Convert.ToHexStringLower(Encoding.UTF8.GetBytes(payload));

        return $"attached-container+{hex}@ssh-remote+{sshHostAlias}";
    }

    private static string[] BuildManualSteps(string containerName)
    {
        return
        [
            "In VS Code, run “Remote-SSH: Connect to Host…” and pick your DevHangar host.",
            "Run “Dev Containers: Attach to Running Container…”.",
            $"Choose {containerName}.",
        ];
    }
}
