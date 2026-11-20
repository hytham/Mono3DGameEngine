using Mono3DGameEngine.GamePackage;
using Mono3DGameEngine.GameStudio;
using Xunit;

namespace Mono3DGameEngine.GamePackage.Tests;

public sealed class GameStudioProjectContextTests
{
    [Fact]
    public void ActivatePersistsProjectAndExplicitDirectoryOverridesIt()
    {
        string projectPath = CreateTemporaryProjectPath();
        string otherProjectPath = CreateTemporaryProjectPath();
        string stateFilePath = Path.Combine(Path.GetTempPath(), $"Mono3DGameEngine.ActiveProject-{Guid.NewGuid():N}.json");
        try
        {
            GameProjectService.Create(projectPath, "Active Project");
            GameProjectService.Create(otherProjectPath, "Other Project");
            var context = new GameStudioProjectContext(stateFilePath);

            Assert.Null(context.GetActiveProjectDirectory());
            Assert.Equal(Path.GetFullPath(projectPath), context.Activate(projectPath));
            Assert.Equal(Path.GetFullPath(projectPath), context.ResolveProjectDirectory());
            Assert.Equal(Path.GetFullPath(otherProjectPath), context.ResolveProjectDirectory(otherProjectPath));
            Assert.Equal(Path.GetFullPath(projectPath), new GameStudioProjectContext(stateFilePath).GetActiveProjectDirectory());
        }
        finally
        {
            DeleteTemporaryProject(projectPath);
            DeleteTemporaryProject(otherProjectPath);
            if (File.Exists(stateFilePath))
                File.Delete(stateFilePath);
        }
    }

    [Fact]
    public void ActivateRejectsInvalidProjectWithoutReplacingCurrentSelection()
    {
        string projectPath = CreateTemporaryProjectPath();
        string invalidProjectPath = CreateTemporaryProjectPath();
        string stateFilePath = Path.Combine(Path.GetTempPath(), $"Mono3DGameEngine.ActiveProject-{Guid.NewGuid():N}.json");
        try
        {
            GameProjectService.Create(projectPath, "Active Project");
            Directory.CreateDirectory(invalidProjectPath);
            var context = new GameStudioProjectContext(stateFilePath);
            context.Activate(projectPath);

            Assert.Throws<FileNotFoundException>(() => context.Activate(invalidProjectPath));

            Assert.Equal(Path.GetFullPath(projectPath), context.GetActiveProjectDirectory());
        }
        finally
        {
            DeleteTemporaryProject(projectPath);
            DeleteTemporaryProject(invalidProjectPath);
            if (File.Exists(stateFilePath))
                File.Delete(stateFilePath);
        }
    }

    [Fact]
    public void ResolveProjectDirectoryRequiresActivationWhenNoExplicitPathExists()
    {
        string stateFilePath = Path.Combine(Path.GetTempPath(), $"Mono3DGameEngine.ActiveProject-{Guid.NewGuid():N}.json");
        try
        {
            var context = new GameStudioProjectContext(stateFilePath);

            GameStudioProjectNotActivatedException exception = Assert.Throws<GameStudioProjectNotActivatedException>(
                () => context.ResolveProjectDirectory());

            Assert.Contains("m3dgame activate", exception.Message, StringComparison.Ordinal);
        }
        finally
        {
            if (File.Exists(stateFilePath))
                File.Delete(stateFilePath);
        }
    }

    private static string CreateTemporaryProjectPath() => Path.Combine(
        Path.GetTempPath(),
        $"Mono3DGameEngine.GameStudioContext.Tests-{Guid.NewGuid():N}");

    private static void DeleteTemporaryProject(string path)
    {
        if (Directory.Exists(path))
            Directory.Delete(path, recursive: true);
    }
}
