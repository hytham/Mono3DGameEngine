using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Mono3DGameEngine.GamePackage;
using Xunit;

namespace Mono3DGameEngine.GamePackage.Tests;

public sealed class GamePackageTests
{
    [Fact]
    public void WriterAndReaderRoundTripPayloadsAndResolveTargetContent()
    {
        using var scene = new MemoryStream(Encoding.UTF8.GetBytes("{\"name\":\"main\"}"));
        using var script = new MemoryStream(Encoding.UTF8.GetBytes("print('ready')"));
        using var sharedContent = new MemoryStream(Encoding.UTF8.GetBytes("shared"));
        using var desktopContent = new MemoryStream(Encoding.UTF8.GetBytes("desktop"));
        using var desktopSharedContent = new MemoryStream(Encoding.UTF8.GetBytes("desktop shared"));
        var sources = new[]
        {
            new GamePackageFileSource("scenes/main.json", GamePackageFileKinds.Scene, scene),
            new GamePackageFileSource("scripts/common/bootstrap.lua", GamePackageFileKinds.Script, script),
            new GamePackageFileSource("content/common/Content/Shared.xnb", GamePackageFileKinds.Content, sharedContent),
            new GamePackageFileSource("content/desktop/Content/Platform.xnb", GamePackageFileKinds.Content, desktopContent),
            new GamePackageFileSource("content/desktop/Content/Shared.xnb", GamePackageFileKinds.Content, desktopSharedContent)
        };
        using var packageStream = new MemoryStream();

        GamePackageManifest writtenManifest = GamePackageWriter.Write(
            packageStream,
            CreateManifest(),
            sources);

        Assert.Equal(
            writtenManifest.Files.OrderBy(file => file.Path, StringComparer.Ordinal).Select(file => file.Path),
            writtenManifest.Files.Select(file => file.Path));

        packageStream.Position = 0;
        using var reader = GamePackageReader.Open(packageStream, leaveOpen: true);

        Assert.Equal("com.example.mygame", reader.Manifest.Game.Id);
        Assert.Equal(
            "{\"name\":\"main\"}",
            ReadText(reader.OpenRead("scenes/main.json")));
        Assert.True(reader.TryResolveContentPath("Content/shared.xnb", "desktop", out string? desktopPath));
        Assert.Equal("content/desktop/Content/Shared.xnb", desktopPath);
        Assert.True(reader.TryResolveContentPath("Content/Shared.xnb", "browser-wasm", out string? commonPath));
        Assert.Equal("content/common/Content/Shared.xnb", commonPath);
        Assert.False(reader.TryResolveContentPath("Content/Missing.xnb", "desktop", out _));
    }

    [Fact]
    public void WriterProducesStableArchiveForIdenticalInputs()
    {
        byte[] first = WriteSamplePackage();
        byte[] second = WriteSamplePackage();

        Assert.Equal(first, second);
    }

    [Fact]
    public void RuntimeApiCompatibilityUsesInclusiveMinimumAndExclusiveMaximum()
    {
        var requirement = new GamePackageRuntimeApi
        {
            Minimum = "1.2.0",
            MaximumExclusive = "2.0.0"
        };

        Assert.True(GamePackageManifestValidator.IsRuntimeApiVersionCompatible(requirement, "1.2.0"));
        Assert.True(GamePackageManifestValidator.IsRuntimeApiVersionCompatible(requirement, "1.9.9"));
        Assert.False(GamePackageManifestValidator.IsRuntimeApiVersionCompatible(requirement, "1.1.9"));
        Assert.False(GamePackageManifestValidator.IsRuntimeApiVersionCompatible(requirement, "2.0.0"));
        Assert.False(GamePackageManifestValidator.IsRuntimeApiVersionCompatible(requirement, "invalid"));
    }

    [Fact]
    public void ReaderRejectsUnsupportedFormatVersion()
    {
        GamePackageManifest manifest = CreateManifest();
        manifest.FormatVersion = 2;
        byte[] package = CreateRawPackage(
            manifest,
            ("scenes/main.json", "{\"name\":\"main\"}"));

        Assert.Throws<GamePackageException>(() => OpenPackage(package));
    }

    [Fact]
    public void ReaderRejectsDuplicateManifestProperties()
    {
        const string scene = "{\"name\":\"main\"}";
        GamePackageManifest manifest = CreateManifest(
            FileRecord("scenes/main.json", GamePackageFileKinds.Scene, scene));
        string json = JsonSerializer.Serialize(
            manifest,
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        json = json.Replace(
            "\"formatVersion\":1,",
            "\"formatVersion\":1,\"formatVersion\":1,",
            StringComparison.Ordinal);
        byte[] package = CreateRawPackage(
            json,
            ("scenes/main.json", scene));

        Assert.Throws<GamePackageException>(() => OpenPackage(package));
    }

    [Fact]
    public void ReaderRejectsMissingRequiredManifestFields()
    {
        const string scene = "{\"name\":\"main\"}";
        GamePackageManifest manifest = CreateManifest(
            FileRecord("scenes/main.json", GamePackageFileKinds.Scene, scene));
        string json = JsonSerializer.Serialize(
            manifest,
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        json = json.Replace("\"formatVersion\":1,", string.Empty, StringComparison.Ordinal);
        byte[] package = CreateRawPackage(
            json,
            ("scenes/main.json", scene));

        Assert.Throws<GamePackageException>(() => OpenPackage(package));
    }

    [Fact]
    public void ReaderRejectsPathTraversal()
    {
        const string payload = "escape";
        GamePackageManifest manifest = CreateManifest(
            FileRecord("../escape", GamePackageFileKinds.Scene, payload));
        manifest.EntryScene = "../escape";
        byte[] package = CreateRawPackage(manifest, ("../escape", payload));

        Assert.Throws<GamePackageException>(() => OpenPackage(package));
    }

    [Fact]
    public void ReaderRejectsUnlistedPayloadEntries()
    {
        const string scene = "{\"name\":\"main\"}";
        GamePackageManifest manifest = CreateManifest(
            FileRecord("scenes/main.json", GamePackageFileKinds.Scene, scene));
        byte[] package = CreateRawPackage(
            manifest,
            ("scenes/main.json", scene),
            ("assets/common/extra.bin", "unlisted"));

        Assert.Throws<GamePackageException>(() => OpenPackage(package));
    }

    [Fact]
    public void ReaderRejectsMissingListedPayloadEntries()
    {
        const string scene = "{\"name\":\"main\"}";
        GamePackageManifest manifest = CreateManifest(
            FileRecord("scenes/main.json", GamePackageFileKinds.Scene, scene));
        byte[] package = CreateRawPackage(manifest);

        Assert.Throws<GamePackageException>(() => OpenPackage(package));
    }

    [Fact]
    public void ReaderRejectsHashMismatchBeforeExposingPayloads()
    {
        const string expected = "{\"name\":\"main\"}";
        const string actual = "{\"name\":\"else\"}";
        GamePackageManifest manifest = CreateManifest(
            FileRecord("scenes/main.json", GamePackageFileKinds.Scene, expected));
        byte[] package = CreateRawPackage(manifest, ("scenes/main.json", actual));

        Assert.Throws<GamePackageException>(() => OpenPackage(package));
    }

    [Fact]
    public void ReaderRejectsCaseCollidingArchivePaths()
    {
        const string scene = "{\"name\":\"main\"}";
        GamePackageManifest manifest = CreateManifest(
            FileRecord("scenes/main.json", GamePackageFileKinds.Scene, scene),
            FileRecord("assets/common/A.bin", GamePackageFileKinds.Asset, "a"),
            FileRecord("assets/common/a.bin", GamePackageFileKinds.Asset, "b"));
        byte[] package = CreateRawPackage(
            manifest,
            ("scenes/main.json", scene),
            ("assets/common/A.bin", "a"),
            ("assets/common/a.bin", "b"));

        Assert.Throws<GamePackageException>(() => OpenPackage(package));
    }

    [Fact]
    public void ReaderRejectsMissingManifest()
    {
        using var output = new MemoryStream();
        using (var archive = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
        {
            ZipArchiveEntry entry = archive.CreateEntry("scenes/main.json");
            using Stream content = entry.Open();
            byte[] bytes = Encoding.UTF8.GetBytes("{}");
            content.Write(bytes, 0, bytes.Length);
        }

        Assert.Throws<GamePackageException>(() => OpenPackage(output.ToArray()));
    }

    [Fact]
    public void ReaderEnforcesPerEntrySizeLimit()
    {
        byte[] package = WriteSamplePackage();
        using var stream = new MemoryStream(package);
        var limits = new GamePackageLimits(
            maxArchiveBytes: 1024 * 1024,
            maxManifestBytes: 64 * 1024,
            maxEntries: 100,
            maxEntryBytes: 2,
            maxTotalUncompressedBytes: 1024 * 1024);

        Assert.Throws<GamePackageException>(() => GamePackageReader.Open(stream, limits));
    }

    [Fact]
    public void WriterRejectsUnsafePayloadPath()
    {
        using var payload = new MemoryStream(Encoding.UTF8.GetBytes("unsafe"));
        using var package = new MemoryStream();
        var source = new GamePackageFileSource("../escape", GamePackageFileKinds.Data, payload);

        Assert.Throws<GamePackageException>(
            () => GamePackageWriter.Write(package, CreateManifest(), new[] { source }));
    }

    [Fact]
    public void WriterCountsManifestAgainstEntryLimit()
    {
        using var payload = new MemoryStream(Encoding.UTF8.GetBytes("{}"));
        using var package = new MemoryStream();
        var limits = new GamePackageLimits(
            maxArchiveBytes: 1024 * 1024,
            maxManifestBytes: 64 * 1024,
            maxEntries: 1,
            maxEntryBytes: 1024,
            maxTotalUncompressedBytes: 1024);
        var source = new GamePackageFileSource(
            "scenes/main.json",
            GamePackageFileKinds.Scene,
            payload);

        Assert.Throws<GamePackageException>(
            () => GamePackageWriter.Write(package, CreateManifest(), new[] { source }, limits));
    }

    private static GamePackageReader OpenPackage(byte[] package)
    {
        return GamePackageReader.Open(new MemoryStream(package));
    }

    private static byte[] WriteSamplePackage()
    {
        using var output = new MemoryStream();
        using var scene = new MemoryStream(Encoding.UTF8.GetBytes("{\"name\":\"main\"}"));
        using var asset = new MemoryStream(Encoding.UTF8.GetBytes("asset"));
        GamePackageWriter.Write(
            output,
            CreateManifest(),
            new[]
            {
                new GamePackageFileSource("scenes/main.json", GamePackageFileKinds.Scene, scene),
                new GamePackageFileSource("assets/common/asset.bin", GamePackageFileKinds.Asset, asset)
            });
        return output.ToArray();
    }

    private static GamePackageManifest CreateManifest(params GamePackageFile[] files)
    {
        return new GamePackageManifest
        {
            Game = new GamePackageGame
            {
                Id = "com.example.mygame",
                Title = "My Game",
                Version = "1.0.0"
            },
            RuntimeApi = new GamePackageRuntimeApi
            {
                Minimum = "1.0.0",
                MaximumExclusive = null
            },
            EntryScene = "scenes/main.json",
            ScriptRuntime = new GamePackageScriptRuntime
            {
                Id = "lua",
                ApiVersion = 1
            },
            Files = files.ToList()
        };
    }

    private static GamePackageFile FileRecord(string path, string kind, string content)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(content);
        return new GamePackageFile
        {
            Path = path,
            Kind = kind,
            SizeBytes = bytes.Length,
            Sha256 = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant()
        };
    }

    private static byte[] CreateRawPackage(
        GamePackageManifest manifest,
        params (string Path, string Content)[] payloads)
    {
        byte[] manifestBytes = JsonSerializer.SerializeToUtf8Bytes(
            manifest,
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        return CreateRawPackage(Encoding.UTF8.GetString(manifestBytes), payloads);
    }

    private static byte[] CreateRawPackage(
        string manifestJson,
        params (string Path, string Content)[] payloads)
    {
        using var output = new MemoryStream();
        using (var archive = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
        {
            var directories = new HashSet<string>(StringComparer.Ordinal);
            foreach ((string path, string content) in payloads)
            {
                string? directory = Path.GetDirectoryName(path)?.Replace('\\', '/');
                while (!string.IsNullOrEmpty(directory))
                {
                    if (directories.Add(directory))
                        archive.CreateEntry(directory + "/");
                    directory = Path.GetDirectoryName(directory)?.Replace('\\', '/');
                }

                ZipArchiveEntry entry = archive.CreateEntry(path);
                using Stream entryStream = entry.Open();
                byte[] bytes = Encoding.UTF8.GetBytes(content);
                entryStream.Write(bytes, 0, bytes.Length);
            }

            ZipArchiveEntry manifestEntry = archive.CreateEntry("manifest.json");
            using Stream manifestStream = manifestEntry.Open();
            byte[] manifestBytes = Encoding.UTF8.GetBytes(manifestJson);
            manifestStream.Write(manifestBytes, 0, manifestBytes.Length);
        }

        return output.ToArray();
    }

    private static string ReadText(Stream stream)
    {
        using (stream)
        using (var reader = new StreamReader(stream, Encoding.UTF8))
            return reader.ReadToEnd();
    }
}
