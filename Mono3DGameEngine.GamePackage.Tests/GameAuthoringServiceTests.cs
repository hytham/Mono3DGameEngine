using System.Text.Json;
using Mono3DGameEngine.GamePackage;
using Mono3DGameEngine.GameStudio;
using Xunit;

namespace Mono3DGameEngine.GamePackage.Tests;

public sealed class GameAuthoringServiceTests
{
    [Fact]
    public void SceneCommandsCreateScenesAndAddValidatedObjects()
    {
        string project = CreateTempDirectory();
        try
        {
            GameProjectService.Create(project, "Authoring Test");
            string createdScene = GameAuthoringService.CreateScene(project, "level-two", makeEntryScene: true);
            GameAuthoringService.AddGameObject(project, createdScene, "Hero", "primitiveRenderer", new[] { 1f, 2f, 3f });

            GameProjectValidationResult result = GameProjectService.Validate(project);
            using JsonDocument scene = JsonDocument.Parse(File.ReadAllText(Path.Combine(project, "scenes", "level-two.json")));
            JsonElement hero = scene.RootElement.GetProperty("objects")[0];

            Assert.Equal("scenes/level-two.json", result.EntryScene);
            Assert.Equal("Hero", hero.GetProperty("name").GetString());
            Assert.Equal(1f, hero.GetProperty("transform").GetProperty("position")[0].GetSingle());
            Assert.Equal("primitiveRenderer", hero.GetProperty("components")[0].GetProperty("type").GetString());
        }
        finally
        {
            DeleteDirectory(project);
        }
    }

    [Fact]
    public void SceneObjectAddRejectsTraversalAndDuplicateNames()
    {
        string project = CreateTempDirectory();
        try
        {
            GameProjectService.Create(project);
            Assert.Throws<ArgumentException>(() => GameAuthoringService.CreateScene(project, "../escape"));
            GameAuthoringService.AddGameObject(project, "main", "Hero");

            GamePackageException exception = Assert.Throws<GamePackageException>(
                () => GameAuthoringService.AddGameObject(project, "main", "Hero"));

            Assert.Contains("already contains", exception.Message, StringComparison.Ordinal);
            Assert.False(File.Exists(Path.Combine(Path.GetDirectoryName(project)!, "escape.json")));
        }
        finally
        {
            DeleteDirectory(project);
        }
    }

    [Fact]
    public void SceneValidatorRejectsComponentsThePlayerCannotLoad()
    {
        using var scene = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
            "{\"name\":\"main\",\"objects\":[{\"name\":\"Hero\",\"components\":[{\"type\":\"unknown\"}]}]}"));

        GamePackageException exception = Assert.Throws<GamePackageException>(
            () => GamePackageSceneValidator.Validate(scene, "scenes/main.json"));

        Assert.Equal("scenes/main.json", exception.FilePath);
        Assert.Contains("not supported by scene-json-v1", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ScriptAndAssetOperationsCreateProjectFilesWithoutOverwriting()
    {
        string project = CreateTempDirectory();
        string source = Path.Combine(Path.GetTempPath(), $"asset-{Guid.NewGuid():N}.txt");
        try
        {
            GameProjectService.Create(project);
            File.WriteAllText(source, "asset-payload");

            string scriptPath = GameAuthoringService.CreateScript(project, "logic/start.lua");
            string assetPath = GameAuthoringService.AddAsset(project, source, "images/icon.txt");

            Assert.Equal("scripts/logic/start.lua", scriptPath);
            Assert.Equal("assets/common/images/icon.txt", assetPath);
            Assert.Contains("function on_start", File.ReadAllText(Path.Combine(project, "scripts", "logic", "start.lua")), StringComparison.Ordinal);
            Assert.Equal("asset-payload", File.ReadAllText(Path.Combine(project, "assets", "common", "images", "icon.txt")));
            Assert.Equal("lua", JsonDocument.Parse(File.ReadAllText(Path.Combine(project, "manifest.json"))).RootElement.GetProperty("scriptRuntime").GetProperty("id").GetString());
            Assert.Equal(3, GameProjectService.Validate(project).FileCount);
        }
        finally
        {
            DeleteDirectory(project);
            if (File.Exists(source))
                File.Delete(source);
        }
    }

    [Fact]
    public void DesktopBuildWritesInspectablePackageAndRejectsUnsupportedTargetsAndScripts()
    {
        string project = CreateTempDirectory();
        string output = Path.Combine(Path.GetTempPath(), $"build-{Guid.NewGuid():N}.m3dgame");
        try
        {
            GameProjectService.Create(project);
            string result = GameAuthoringService.Build(project, "desktop", output);
            using (FileStream stream = File.OpenRead(result))
            using (GamePackageReader package = GamePackageReader.Open(stream))
                Assert.Equal("scenes/main.json", package.Manifest.EntryScene);

            Assert.Throws<GamePackageException>(() => GameAuthoringService.Build(project, "browser", output));
            GameAuthoringService.CreateScript(project, "logic.lua");
            GamePackageException exception = Assert.Throws<GamePackageException>(
                () => GameAuthoringService.Build(project, "desktop", output));
            Assert.Contains("cannot execute Lua", exception.Message, StringComparison.Ordinal);
        }
        finally
        {
            DeleteDirectory(project);
            if (File.Exists(output))
                File.Delete(output);
        }
    }

    private static string CreateTempDirectory()
    {
        string path = Path.Combine(Path.GetTempPath(), $"Mono3DGameEngine.Authoring-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }

    private static void DeleteDirectory(string path)
    {
        if (Directory.Exists(path))
            Directory.Delete(path, recursive: true);
    }
}
