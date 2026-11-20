using Mono3DGameEngine.GameStudio;
using Xunit;

namespace Mono3DGameEngine.GamePackage.Tests;

public sealed class GameProjectServiceTests
{
    [Fact]
    public void CreateProjectProducesValidMetadataAndEntryScene()
    {
        string projectPath = CreateTemporaryProjectPath();
        try
        {
            string createdPath = GameProjectService.Create(projectPath, "Sample Project");

            GameProjectValidationResult result = GameProjectService.Validate(createdPath);

            Assert.Equal(Path.GetFullPath(projectPath), createdPath);
            Assert.Equal("com.example.sample-project", result.GameId);
            Assert.Equal("Sample Project", result.Title);
            Assert.Equal("scenes/main.json", result.EntryScene);
            Assert.Equal(1, result.FileCount);
            Assert.True(File.Exists(Path.Combine(projectPath, "manifest.json")));
            Assert.True(File.Exists(Path.Combine(projectPath, "scenes", "main.json")));
        }
        finally
        {
            DeleteTemporaryProject(projectPath);
        }
    }

    [Fact]
    public void ValidateRejectsSceneWithMissingRequiredFields()
    {
        string projectPath = CreateTemporaryProjectPath();
        try
        {
            GameProjectService.Create(projectPath);
            File.WriteAllText(Path.Combine(projectPath, "scenes", "main.json"), "{}");

            GamePackageException exception = Assert.Throws<GamePackageException>(
                () => GameProjectService.Validate(projectPath));

            Assert.Contains("missing required property 'name'", exception.Message, StringComparison.Ordinal);
            Assert.Equal("scenes/main.json", exception.FilePath);
        }
        finally
        {
            DeleteTemporaryProject(projectPath);
        }
    }

    [Fact]
    public void CreateProjectRejectsNonEmptyDirectoryWithoutOverwritingFiles()
    {
        string projectPath = CreateTemporaryProjectPath();
        Directory.CreateDirectory(projectPath);
        string existingFile = Path.Combine(projectPath, "keep.txt");
        File.WriteAllText(existingFile, "keep");
        try
        {
            Assert.Throws<IOException>(() => GameProjectService.Create(projectPath));
            Assert.Equal("keep", File.ReadAllText(existingFile));
        }
        finally
        {
            DeleteTemporaryProject(projectPath);
        }
    }

    private static string CreateTemporaryProjectPath() => Path.Combine(
        Path.GetTempPath(),
        $"Mono3DGameEngine.GameProject.Tests-{Guid.NewGuid():N}");

    private static void DeleteTemporaryProject(string path)
    {
        if (Directory.Exists(path))
            Directory.Delete(path, recursive: true);
    }
}
