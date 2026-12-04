using System.Text.Json.Nodes;
using Mono3DGameEngine.GamePackage;
using Mono3DGameEngine.GameStudio;
using Xunit;

namespace Mono3DGameEngine.GamePackage.Tests;

public sealed class AssetCatalogServiceTests
{
    [Fact]
    public void ImportAssignsStableIdAndPackOmitsProjectCatalog()
    {
        string project = CreateTempDirectory();
        string source = Path.Combine(Path.GetTempPath(), $"asset-{Guid.NewGuid():N}.png");
        string output = Path.Combine(Path.GetTempPath(), $"game-{Guid.NewGuid():N}.m3dgame");
        string secondOutput = Path.Combine(Path.GetTempPath(), $"game-{Guid.NewGuid():N}.m3dgame");
        try
        {
            GameProjectService.Create(project, "Asset Catalog Test");
            File.WriteAllBytes(source, new byte[] { 1, 2, 3, 4 });

            GameAsset asset = AssetCatalogService.Import(project, source, "textures/icon.png");
            IReadOnlyList<GameAsset> validated = AssetCatalogService.Validate(project);
            string packagePath = Path.Combine(project, "assets", "common", "textures", "icon.png");

            Assert.Equal(1, validated.Count);
            Assert.Equal(asset.Id, validated[0].Id);
            Assert.Equal(4, asset.SizeBytes);
            Assert.Equal(64, asset.Sha256.Length);
            Assert.True(File.Exists(Path.Combine(project, AssetCatalogService.CatalogFileName)));
            Assert.Equal(2, GameProjectService.Validate(project).FileCount);

            GameAuthoringService.Pack(project, output);
            using var package = GamePackageReader.Open(File.OpenRead(output));
            Assert.Contains(package.Manifest.Files, file => file.Path == "assets/common/textures/icon.png");
            Assert.DoesNotContain(package.Manifest.Files, file => file.Path == AssetCatalogService.CatalogFileName);
            Assert.True(File.Exists(packagePath));
            GameAuthoringService.Pack(project, secondOutput);
            Assert.Equal(File.ReadAllBytes(output), File.ReadAllBytes(secondOutput));
        }
        finally
        {
            DeleteFile(source);
            DeleteFile(output);
            DeleteFile(secondOutput);
            DeleteDirectory(project);
        }
    }

    [Fact]
    public void RenameKeepsStableIdAndRedirectsOldPath()
    {
        string project = CreateTempDirectory();
        string source = Path.Combine(Path.GetTempPath(), $"asset-{Guid.NewGuid():N}.bin");
        try
        {
            GameProjectService.Create(project);
            File.WriteAllBytes(source, new byte[] { 9, 8, 7 });
            GameAsset original = AssetCatalogService.Import(project, source, "models/prop.bin");

            GameAsset renamed = AssetCatalogService.Rename(project, original.Id, "models/world/prop.bin");

            Assert.Equal(original.Id, renamed.Id);
            Assert.Equal("assets/common/models/world/prop.bin", AssetCatalogService.ResolvePath(project, original.Id));
            Assert.True(AssetCatalogService.TryResolveId(project, "models/prop.bin", out string? redirectedId));
            Assert.Equal(original.Id, redirectedId);
            Assert.False(File.Exists(Path.Combine(project, "assets", "common", "models", "prop.bin")));
            Assert.True(File.Exists(Path.Combine(project, "assets", "common", "models", "world", "prop.bin")));
            Assert.Single(AssetCatalogService.Validate(project));
        }
        finally
        {
            DeleteFile(source);
            DeleteDirectory(project);
        }
    }

    [Fact]
    public void ValidationRejectsRedirectsToUnknownAssetIds()
    {
        string project = CreateTempDirectory();
        string source = Path.Combine(Path.GetTempPath(), $"asset-{Guid.NewGuid():N}.bin");
        try
        {
            GameProjectService.Create(project);
            File.WriteAllBytes(source, new byte[] { 1, 2, 3 });
            GameAsset asset = AssetCatalogService.Import(project, source, "models/prop.bin");
            AssetCatalogService.Rename(project, asset.Id, "models/renamed/prop.bin");

            string catalogPath = Path.Combine(project, AssetCatalogService.CatalogFileName);
            JsonObject catalog = JsonNode.Parse(File.ReadAllText(catalogPath))!.AsObject();
            catalog["redirects"]!["assets/common/models/prop.bin"] = Guid.NewGuid().ToString("N");
            File.WriteAllText(catalogPath, catalog.ToJsonString());

            Assert.Throws<GamePackageException>(() => AssetCatalogService.Validate(project));
        }
        finally
        {
            DeleteFile(source);
            DeleteDirectory(project);
        }
    }

    [Fact]
    public void ValidationRejectsModifiedCatalogAssetAndUnsafePaths()
    {
        string project = CreateTempDirectory();
        string source = Path.Combine(Path.GetTempPath(), $"asset-{Guid.NewGuid():N}.png");
        try
        {
            GameProjectService.Create(project);
            File.WriteAllBytes(source, new byte[] { 1, 2, 3 });
            GameAsset asset = AssetCatalogService.Import(project, source, "icon.png");
            File.WriteAllBytes(Path.Combine(project, "assets", "common", "icon.png"), new byte[] { 3, 2, 1 });

            Assert.Throws<GamePackageException>(() => AssetCatalogService.Validate(project));
            Assert.Throws<GamePackageException>(() => GameAuthoringService.Pack(
                project,
                Path.Combine(Path.GetTempPath(), $"invalid-{Guid.NewGuid():N}.m3dgame")));
            Assert.Throws<ArgumentException>(() => AssetCatalogService.Import(project, source, "../escape.png"));
            Assert.Throws<ArgumentException>(() => AssetCatalogService.Rename(project, asset.Id, "C:\\escape.png"));
        }
        finally
        {
            DeleteFile(source);
            DeleteDirectory(project);
        }
    }

    private static string CreateTempDirectory() => Path.Combine(
        Path.GetTempPath(), $"Mono3DGameEngine.AssetCatalog.Tests-{Guid.NewGuid():N}");

    private static void DeleteFile(string path)
    {
        if (File.Exists(path))
            File.Delete(path);
    }

    private static void DeleteDirectory(string path)
    {
        if (Directory.Exists(path))
            Directory.Delete(path, recursive: true);
    }
}
