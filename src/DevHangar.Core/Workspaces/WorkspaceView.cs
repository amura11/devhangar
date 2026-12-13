using DevHangar.Core.Domain;

namespace DevHangar.Core.Workspaces;

/// <param name="RepoHasConfig">
/// Whether the repo currently has its own devcontainer config. When a workspace uses a Detached Config and this is
/// true, the repo has gained a config since (design §6.4).
/// </param>
public record WorkspaceView(Workspace Workspace, bool RepoHasConfig);
