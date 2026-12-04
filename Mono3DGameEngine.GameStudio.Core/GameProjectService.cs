using System.Security.Cryptography;
using System.Text.Json;
using Mono3DGameEngine.GamePackage;

namespace Mono3DGameEngine.GameStudio;

public sealed class GameProject
{
    internal GameProject(
        string rootDirectory,
        string manifestPath,
        GamePackageManifest metadata,
        IReadOnlyList<GameProjectFile> files)
    {
        RootDirectory = rootDirectory;
        ManifestPath = manifestPath;
        Metadata = metadata;
        Files = files;
    }

    public string RootDirectory { get; }
    public string ManifestPath { get; }
    public GamePackageManifest Metadata { get; }
    public IReadOnlyList<GameProjectFile> Files { get; }
}

public sealed record GameProjectFile(string FullPath, string PackagePath, string Kind);

public sealed record GameProjectValidationResult(
    string ProjectDirectory,
    string GameId,
    string Title,
    string EntryScene,
    int FileCount);

public static class GameProjectService
{
    private static readonly JsonSerializerOptions ManifestOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        MaxDepth = 32
    };

    public static string Create(string projectDirectory, string? title = null, string? gameId = null)
    {
        if (string.IsNullOrWhiteSpace(projectDirectory))
            throw new ArgumentException("A project directory is required.", nameof(projectDirectory));
        string root = Path.GetFullPath(projectDirectory);
        if (File.Exists(root))
            throw new IOException($"A file already exists at project path '{root}'.");

        bool createdDirectory = !Directory.Exists(root);
        Directory.CreateDirectory(root);
        if ((File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("The project directory cannot be a symbolic link or reparse point.");
        if (Directory.EnumerateFileSystemEntries(root).Any())
            throw new IOException($"Project directory '{root}' is not empty.");

        string projectTitle = string.IsNullOrWhiteSpace(title)
            ? Path.GetFileName(Path.TrimEndingDirectorySeparator(root))
            : title.Trim();
        if (string.IsNullOrWhiteSpace(projectTitle))
            throw new ArgumentException("A project title is required when the directory has no name.", nameof(title));

        string identifier = string.IsNullOrWhiteSpace(gameId)
            ? $"com.example.{CreateIdentifierSegment(projectTitle)}"
            : gameId.Trim();
        var metadata = new GamePackageManifest
        {
            Game = new GamePackageGame
            {
                Id = identifier,
                Title = projectTitle,
                Version = "1.0.0"
            },
            RuntimeApi = new GamePackageRuntimeApi { Minimum = "1.0.0" },
            EntryScene = "scenes/main.json",
            RequiredCapabilities = new List<string> { "scene-json-v1" }
        };

        try
        {
            GamePackageManifestValidator.ValidateMetadata(metadata);
            string sceneDirectory = Path.Combine(root, "scenes");
            Directory.CreateDirectory(sceneDirectory);
            string sceneName = "main";
            string manifestPath = Path.Combine(root, "manifest.json");
            string scenePath = Path.Combine(sceneDirectory, "main.json");
            File.WriteAllText(manifestPath, JsonSerializer.Serialize(metadata, ManifestOptions));
            File.WriteAllText(scenePath, JsonSerializer.Serialize(
                new { name = sceneName, objects = Array.Empty<object>() },
                ManifestOptions));
        }
        catch
        {
            string manifestPath = Path.Combine(root, "manifest.json");
            string scenePath = Path.Combine(root, "scenes", "main.json");
            if (File.Exists(manifestPath))
                File.Delete(manifestPath);
            if (File.Exists(scenePath))
                File.Delete(scenePath);
            string sceneDirectory = Path.GetDirectoryName(scenePath)!;
            if (Directory.Exists(sceneDirectory) && !Directory.EnumerateFileSystemEntries(sceneDirectory).Any())
                Directory.Delete(sceneDirectory);
            if (createdDirectory && Directory.Exists(root) && !Directory.EnumerateFileSystemEntries(root).Any())
                Directory.Delete(root);
            throw;
        }

        return root;
    }

    public static GameProject LoadAndValidate(string projectDirectory)
    {
        if (string.IsNullOrWhiteSpace(projectDirectory))
            throw new ArgumentException("A project directory is required.", nameof(projectDirectory));
        string root = Path.GetFullPath(projectDirectory);
        if (!Directory.Exists(root))
            throw new DirectoryNotFoundException($"Project directory '{root}' does not exist.");
        if ((File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("The project directory cannot be a symbolic link or reparse point.");

        string manifestPath = Path.Combine(root, "manifest.json");
        if (!File.Exists(manifestPath))
            throw new FileNotFoundException("The project directory must contain manifest.json.", manifestPath);
        if ((File.GetAttributes(manifestPath) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("The project manifest cannot be a symbolic link or reparse point.");

        GamePackageManifest metadata;
        try
        {
            metadata = ReadMetadata(manifestPath);
        }
        catch (JsonException exception)
        {
            throw new GamePackageException("Project manifest does not contain valid JSON.", exception, "manifest.json");
        }
        List<GameProjectFile> files = EnumeratePayloads(root, manifestPath);
        var derivedManifest = new GamePackageManifest
        {
            FormatVersion = metadata.FormatVersion,
            Game = metadata.Game,
            RuntimeApi = metadata.RuntimeApi,
            EntryScene = metadata.EntryScene,
            ScriptRuntime = metadata.ScriptRuntime,
            RequiredCapabilities = metadata.RequiredCapabilities,
            Files = files.Select(file => CreateFileRecord(file)).ToList()
        };
        GamePackageManifestValidator.Validate(derivedManifest);
        ValidateScenes(files);

        return new GameProject(root, manifestPath, metadata, files);
    }

    public static GameProjectValidationResult Validate(string projectDirectory)
    {
        GameProject project = LoadAndValidate(projectDirectory);
        AssetCatalogService.Validate(project);
        return new GameProjectValidationResult(
            project.RootDirectory,
            project.Metadata.Game.Id,
            project.Metadata.Game.Title,
            project.Metadata.EntryScene,
            project.Files.Count);
    }

    private static GamePackageManifest ReadMetadata(string manifestPath)
    {
        using FileStream stream = File.OpenRead(manifestPath);
        using JsonDocument document = JsonDocument.Parse(stream, new JsonDocumentOptions { MaxDepth = 32 });
        JsonElement root = document.RootElement;
        ValidateNoDuplicateProperties(root);
        RequireProperties(root, "formatVersion", "game", "runtimeApi", "entryScene", "requiredCapabilities");
        ValidateAllowedProperties(root, "formatVersion", "game", "runtimeApi", "entryScene", "scriptRuntime", "requiredCapabilities", "files");
        ValidateObject(root.GetProperty("game"), "id", "title", "version");
        ValidateObject(root.GetProperty("runtimeApi"), "minimum", "maximumExclusive");
        if (root.TryGetProperty("scriptRuntime", out JsonElement scriptRuntime) && scriptRuntime.ValueKind != JsonValueKind.Null)
            ValidateObject(scriptRuntime, "id", "apiVersion");
        if (root.TryGetProperty("files", out JsonElement files) &&
            (files.ValueKind != JsonValueKind.Array || files.GetArrayLength() != 0))
        {
            throw new GamePackageException("A project manifest's files property must be omitted or an empty array; files are derived from the project directory.");
        }

        GamePackageManifest metadata = JsonSerializer.Deserialize<GamePackageManifest>(
            root.GetRawText(), ManifestOptions) ?? throw new GamePackageException("The project manifest is empty or null.");
        if (metadata.Files is null || metadata.Files.Count != 0)
            throw new GamePackageException("Project manifest files are derived from the project directory.");
        return metadata;
    }

    private static List<GameProjectFile> EnumeratePayloads(string projectRoot, string manifestPath)
    {
        var result = new List<GameProjectFile>();
        var pendingDirectories = new Stack<string>();
        pendingDirectories.Push(projectRoot);
        while (pendingDirectories.Count > 0)
        {
            string currentDirectory = pendingDirectories.Pop();
            foreach (string entryPath in Directory.EnumerateFileSystemEntries(currentDirectory))
            {
                FileAttributes attributes = File.GetAttributes(entryPath);
                if ((attributes & FileAttributes.ReparsePoint) != 0)
                    throw new IOException($"Symbolic links and reparse points are not supported: '{entryPath}'.");
                if ((attributes & FileAttributes.Directory) != 0)
                {
                    pendingDirectories.Push(entryPath);
                    continue;
                }
                if (string.Equals(entryPath, manifestPath, PathComparison()))
                    continue;

                string packagePath = Path.GetRelativePath(projectRoot, entryPath)
                    .Replace(Path.DirectorySeparatorChar, '/')
                    .Replace(Path.AltDirectorySeparatorChar, '/');
                if (string.Equals(packagePath, AssetCatalogService.CatalogFileName, StringComparison.OrdinalIgnoreCase))
                    continue;
                result.Add(new GameProjectFile(entryPath, packagePath, GetFileKind(packagePath)));
            }
        }

        return result;
    }

    private static GamePackageFile CreateFileRecord(GameProjectFile file)
    {
        using FileStream stream = File.OpenRead(file.FullPath);
        using SHA256 algorithm = SHA256.Create();
        byte[] hash = algorithm.ComputeHash(stream);
        return new GamePackageFile
        {
            Path = file.PackagePath,
            Kind = file.Kind,
            SizeBytes = stream.Length,
            Sha256 = Convert.ToHexString(hash).ToLowerInvariant()
        };
    }

    private static void ValidateScenes(IEnumerable<GameProjectFile> files)
    {
        foreach (GameProjectFile file in files.Where(file => file.Kind == GamePackageFileKinds.Scene))
        {
            var info = new FileInfo(file.FullPath);
            if (info.Length > GamePackageSceneValidator.MaxSceneBytes)
                throw new GamePackageException($"Scene '{file.PackagePath}' exceeds the {GamePackageSceneValidator.MaxSceneBytes}-byte validation limit.");
            using FileStream stream = File.OpenRead(file.FullPath);
            GamePackageSceneValidator.Validate(stream, file.PackagePath);
        }
    }

    private static string GetFileKind(string path)
    {
        if (path.StartsWith("scenes/", StringComparison.Ordinal))
            return GamePackageFileKinds.Scene;
        if (path.StartsWith("scripts/", StringComparison.Ordinal))
        {
            if (!path.EndsWith(".lua", StringComparison.Ordinal))
                throw new GamePackageException($"Only Lua source files are supported under scripts/: '{path}'.");
            return GamePackageFileKinds.Script;
        }
        if (path.StartsWith("assets/common/", StringComparison.Ordinal))
            return GamePackageFileKinds.Asset;
        if (path.StartsWith("content/", StringComparison.Ordinal))
            return GamePackageFileKinds.Content;
        return GamePackageFileKinds.Data;
    }

    private static void ValidateObject(JsonElement element, params string[] requiredProperties)
    {
        if (element.ValueKind != JsonValueKind.Object)
            throw new GamePackageException("Project manifest sections must be JSON objects.");
        ValidateAllowedProperties(element, requiredProperties);
        RequireProperties(element, requiredProperties);
    }

    private static void ValidateAllowedProperties(JsonElement element, params string[] allowedProperties)
    {
        if (element.ValueKind != JsonValueKind.Object)
            throw new GamePackageException("Project manifest sections must be JSON objects.");
        var allowed = new HashSet<string>(allowedProperties, StringComparer.Ordinal);
        foreach (JsonProperty property in element.EnumerateObject())
        {
            if (!allowed.Contains(property.Name))
                throw new GamePackageException($"The project manifest contains unsupported property '{property.Name}'.");
        }
    }

    private static void RequireProperties(JsonElement element, params string[] properties)
    {
        if (element.ValueKind != JsonValueKind.Object)
            throw new GamePackageException("The project manifest root and metadata sections must be JSON objects.");
        foreach (string property in properties)
        {
            if (!element.TryGetProperty(property, out _))
                throw new GamePackageException($"The project manifest is missing required property '{property}'.");
        }
    }

    private static void ValidateNoDuplicateProperties(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (JsonProperty property in element.EnumerateObject())
            {
                if (!names.Add(property.Name))
                    throw new GamePackageException($"The project manifest contains duplicate property '{property.Name}'.");
                ValidateNoDuplicateProperties(property.Value);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement child in element.EnumerateArray())
                ValidateNoDuplicateProperties(child);
        }
    }

    private static string CreateIdentifierSegment(string title)
    {
        var characters = title.ToLowerInvariant()
            .Select(character =>
                character is >= 'a' and <= 'z' or >= '0' and <= '9' ? character : '-');
        string segment = new string(characters.ToArray()).Trim('-');
        return string.IsNullOrEmpty(segment) ? "game" : segment;
    }

    private static StringComparison PathComparison() =>
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
}
