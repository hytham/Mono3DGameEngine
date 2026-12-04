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
    public void SceneObjectsCanBeUpdatedRenamedAndReceiveAdditionalComponents()
    {
        string project = CreateTempDirectory();
        try
        {
            GameProjectService.Create(project, "Object Editing Test");
            GameAuthoringService.AddGameObject(project, "main", "MainCamera", "camera");

            GameAuthoringService.UpdateGameObject(
                project,
                "main",
                "MainCamera",
                newName: "Player",
                position: new[] { 1f, 2f, 3f },
                rotationEulerDegrees: new[] { 0f, 90f, 0f },
                scale: new[] { 2f, 2f, 2f },
                active: false);
            GameAuthoringService.AddGameObjectComponent(project, "main", "Player", "firstPersonCamera");

            Assert.Equal(1, GameProjectService.Validate(project).FileCount);
            using JsonDocument scene = JsonDocument.Parse(File.ReadAllText(Path.Combine(project, "scenes", "main.json")));
            JsonElement player = scene.RootElement.GetProperty("objects")[0];
            Assert.Equal("Player", player.GetProperty("name").GetString());
            Assert.False(player.GetProperty("active").GetBoolean());
            Assert.Equal(1f, player.GetProperty("transform").GetProperty("position")[0].GetSingle());
            Assert.Equal(90f, player.GetProperty("transform").GetProperty("rotationEulerDegrees")[1].GetSingle());
            Assert.Equal(2f, player.GetProperty("transform").GetProperty("scale")[0].GetSingle());
            Assert.Equal(2, player.GetProperty("components").GetArrayLength());
            Assert.Equal("firstPersonCamera", player.GetProperty("components")[1].GetProperty("type").GetString());
        }
        finally
        {
            DeleteDirectory(project);
        }
    }

    [Fact]
    public void SceneObjectRemoveDeletesOnlyNamedObjectAndAdditionalComponentRejectsDuplicates()
    {
        string project = CreateTempDirectory();
        try
        {
            GameProjectService.Create(project, "Object Removal Test");
            GameAuthoringService.AddGameObject(project, "main", "Player", "camera");
            GameAuthoringService.AddGameObject(project, "main", "Sun", "directionalLight");
            GameAuthoringService.AddGameObjectComponent(project, "main", "Player", "firstPersonCamera");

            GamePackageException duplicateComponent = Assert.Throws<GamePackageException>(
                () => GameAuthoringService.AddGameObjectComponent(project, "main", "Player", "firstPersonCamera"));
            Assert.Contains("already has", duplicateComponent.Message, StringComparison.Ordinal);

            GameAuthoringService.RemoveGameObject(project, "main", "Player");
            using JsonDocument scene = JsonDocument.Parse(File.ReadAllText(Path.Combine(project, "scenes", "main.json")));
            JsonElement objects = scene.RootElement.GetProperty("objects");
            Assert.Single(objects.EnumerateArray());
            Assert.Equal("Sun", objects[0].GetProperty("name").GetString());
            Assert.Equal(1, GameProjectService.Validate(project).FileCount);

            GamePackageException missingObject = Assert.Throws<GamePackageException>(
                () => GameAuthoringService.RemoveGameObject(project, "main", "Player"));
            Assert.Contains("does not contain", missingObject.Message, StringComparison.Ordinal);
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
            Assert.True(AssetCatalogService.TryResolveId(project, assetPath, out string? assetId));
            Assert.NotNull(assetId);
            Assert.Equal(assetPath, AssetCatalogService.ResolvePath(project, assetId!));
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
            string scriptBuild = GameAuthoringService.Build(project, "desktop", output);
            using (FileStream stream = File.OpenRead(scriptBuild))
            using (GamePackageReader package = GamePackageReader.Open(stream))
                Assert.Contains(package.Manifest.Files, file => file.Kind == GamePackageFileKinds.Script);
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
