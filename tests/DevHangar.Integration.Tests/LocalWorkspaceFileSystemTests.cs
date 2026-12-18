using DevHangar.Core;
using DevHangar.Core.Domain;
using DevHangar.Core.Infrastructure;

namespace DevHangar.Integration.Tests;

public sealed class LocalWorkspaceFileSystemTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"devhangar-workspaces-{Guid.NewGuid():N}");

    [Fact]
    public void GetRepoDirectory_UsesTheWorkspacesRepoFolder()
    {
        var fileSystem = CreateFileSystem();
        var workspace = new Workspace { Slug = "demo", RepoFolder = "my-app" };

        var directory = fileSystem.GetRepoDirectory(workspace);

        Assert.Equal(Path.Combine(_root, "workspaces", "demo", "my-app"), directory);
    }

    [Fact]
    public void MoveRepoFolder_WithClone_MovesItsContents()
    {
        var fileSystem = CreateFileSystem();
        var workspace = new Workspace { Slug = "demo", RepoFolder = "repo" };
        var marker = CreateClonedFile(fileSystem, workspace);

        fileSystem.MoveRepoFolder(workspace, "my-app");

        var movedMarker = Path.Combine(_root, "workspaces", "demo", "my-app", Path.GetFileName(marker));
        Assert.True(File.Exists(movedMarker));
        Assert.False(File.Exists(marker));
    }

    [Fact]
    public void MoveRepoFolder_WhenTargetExists_ThrowsConflictAndLeavesTheCloneInPlace()
    {
        var fileSystem = CreateFileSystem();
        var workspace = new Workspace { Slug = "demo", RepoFolder = "repo" };
        var marker = CreateClonedFile(fileSystem, workspace);
        Directory.CreateDirectory(Path.Combine(_root, "workspaces", "demo", "my-app"));

        var exception = Assert.Throws<DevHangarException>(() => fileSystem.MoveRepoFolder(workspace, "my-app"));

        Assert.Equal(DevHangarErrorKind.Conflict, exception.Kind);
        Assert.True(File.Exists(marker));
    }

    [Fact]
    public void MoveRepoFolder_WithoutClone_DoesNothing()
    {
        var fileSystem = CreateFileSystem();
        var workspace = new Workspace { Slug = "demo", RepoFolder = "repo" };

        fileSystem.MoveRepoFolder(workspace, "my-app");

        Assert.False(Directory.Exists(Path.Combine(_root, "workspaces", "demo", "my-app")));
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private LocalWorkspaceFileSystem CreateFileSystem()
    {
        return new LocalWorkspaceFileSystem(new DevHangarOptions { DataDir = _root });
    }

    private static string CreateClonedFile(LocalWorkspaceFileSystem fileSystem, Workspace workspace)
    {
        var repoDirectory = fileSystem.GetRepoDirectory(workspace);
        Directory.CreateDirectory(repoDirectory);

        var marker = Path.Combine(repoDirectory, "README.md");
        File.WriteAllText(marker, "hello");

        return marker;
    }
}
