using System.Text.Json;
using System.Text.Json.Nodes;
using Mono3DGameEngine.GamePackage;

namespace Mono3DGameEngine.GameStudio;

public static class GameAuthoringService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        MaxDepth = 32
    };

    public static string CreateScene(string projectDirectory, string sceneName, bool makeEntryScene = false)
    {
        GameProject project = GameProjectService.LoadAndValidate(projectDirectory);
        string segment = NormalizeSceneName(sceneName);
        string packagePath = $"scenes/{segment}.json";
        string destination = ResolveProjectFile(project.RootDirectory, packagePath);
        if (File.Exists(destination))
            throw new IOException($"Scene '{packagePath}' already exists.");

        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        WriteJsonAtomically(destination, new { name = segment, objects = Array.Empty<object>() });
        if (makeEntryScene)
        {
            project.Metadata.EntryScene = packagePath;
            try
            {
                SaveMetadata(project);
            }
            catch
            {
                File.Delete(destination);
                throw;
            }
        }

        return packagePath;
    }

    public static void AddGameObject(
        string projectDirectory,
        string scenePath,
        string name,
        string? componentType = null,
        float[]? position = null)
    {
        GameProject project = GameProjectService.LoadAndValidate(projectDirectory);
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("A game object name is required.", nameof(name));
        if (position is not null && (position.Length != 3 || position.Any(value => !float.IsFinite(value))))
            throw new ArgumentException("Position must contain exactly three finite numbers.", nameof(position));

        string packagePath = NormalizeScenePath(scenePath);
        string fullPath = ResolveProjectFile(project.RootDirectory, packagePath);
        if (!File.Exists(fullPath))
            throw new FileNotFoundException($"Scene '{packagePath}' does not exist.", fullPath);

        JsonObject scene = ReadScene(fullPath, packagePath);
        JsonArray objects = scene["objects"]!.AsArray();
        if (objects.Any(item => string.Equals((string?)item?["name"], name, StringComparison.Ordinal)))
            throw new GamePackageException($"Scene '{packagePath}' already contains an object named '{name}'.");

        var gameObject = new JsonObject { ["name"] = name };
        if (position is not null)
        {
            gameObject["transform"] = new JsonObject
            {
                ["position"] = new JsonArray(position.Select(value => (JsonNode?)JsonValue.Create(value)).ToArray())
            };
        }
        if (!string.IsNullOrWhiteSpace(componentType))
            gameObject["components"] = new JsonArray(CreateComponent(componentType));

        objects.Add(gameObject);
        WriteSceneAtomically(fullPath, packagePath, scene);
    }

    public static void UpdateGameObject(
        string projectDirectory,
        string scenePath,
        string name,
        string? newName = null,
        float[]? position = null,
        float[]? rotationEulerDegrees = null,
        float[]? scale = null,
        bool? active = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("A game object name is required.", nameof(name));
        if (newName is not null && string.IsNullOrWhiteSpace(newName))
            throw new ArgumentException("A replacement game object name cannot be empty.", nameof(newName));
        if (newName is null && position is null && rotationEulerDegrees is null && scale is null && active is null)
            throw new ArgumentException("At least one game object property must be specified.");
        ValidateVector(position, nameof(position));
        ValidateVector(rotationEulerDegrees, nameof(rotationEulerDegrees));
        ValidateVector(scale, nameof(scale));

        GameProject project = GameProjectService.LoadAndValidate(projectDirectory);
        string packagePath = NormalizeScenePath(scenePath);
        string fullPath = ResolveProjectFile(project.RootDirectory, packagePath);
        if (!File.Exists(fullPath))
            throw new FileNotFoundException($"Scene '{packagePath}' does not exist.", fullPath);

        JsonObject scene = ReadScene(fullPath, packagePath);
        JsonArray objects = scene["objects"]!.AsArray();
        int objectIndex = FindGameObjectIndex(objects, name, packagePath);
        JsonObject gameObject = objects[objectIndex]!.AsObject();
        if (newName is not null)
        {
            for (int index = 0; index < objects.Count; index++)
            {
                if (index != objectIndex && string.Equals((string?)objects[index]?["name"], newName, StringComparison.Ordinal))
                    throw new GamePackageException($"Scene '{packagePath}' already contains an object named '{newName}'.");
            }
            gameObject["name"] = newName;
        }

        if (position is not null || rotationEulerDegrees is not null || scale is not null)
        {
            JsonObject transform = gameObject["transform"] as JsonObject ?? new JsonObject();
            gameObject["transform"] = transform;
            if (position is not null)
                transform["position"] = ToJsonArray(position);
            if (rotationEulerDegrees is not null)
                transform["rotationEulerDegrees"] = ToJsonArray(rotationEulerDegrees);
            if (scale is not null)
                transform["scale"] = ToJsonArray(scale);
        }
        if (active.HasValue)
            gameObject["active"] = active.Value;

        WriteSceneAtomically(fullPath, packagePath, scene);
    }

    public static void RemoveGameObject(string projectDirectory, string scenePath, string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("A game object name is required.", nameof(name));

        GameProject project = GameProjectService.LoadAndValidate(projectDirectory);
        string packagePath = NormalizeScenePath(scenePath);
        string fullPath = ResolveProjectFile(project.RootDirectory, packagePath);
        if (!File.Exists(fullPath))
            throw new FileNotFoundException($"Scene '{packagePath}' does not exist.", fullPath);

        JsonObject scene = ReadScene(fullPath, packagePath);
        JsonArray objects = scene["objects"]!.AsArray();
        int objectIndex = FindGameObjectIndex(objects, name, packagePath);
        objects.RemoveAt(objectIndex);
        WriteSceneAtomically(fullPath, packagePath, scene);
    }

    public static void AddGameObjectComponent(
        string projectDirectory,
        string scenePath,
        string objectName,
        string componentType)
    {
        if (string.IsNullOrWhiteSpace(objectName))
            throw new ArgumentException("A game object name is required.", nameof(objectName));
        if (string.IsNullOrWhiteSpace(componentType))
            throw new ArgumentException("A component type is required.", nameof(componentType));
        JsonObject component = CreateComponent(componentType);

        GameProject project = GameProjectService.LoadAndValidate(projectDirectory);
        string packagePath = NormalizeScenePath(scenePath);
        string fullPath = ResolveProjectFile(project.RootDirectory, packagePath);
        if (!File.Exists(fullPath))
            throw new FileNotFoundException($"Scene '{packagePath}' does not exist.", fullPath);

        JsonObject scene = ReadScene(fullPath, packagePath);
        JsonArray objects = scene["objects"]!.AsArray();
        JsonObject gameObject = objects[FindGameObjectIndex(objects, objectName, packagePath)]!.AsObject();
        JsonArray components = gameObject["components"] as JsonArray ?? new JsonArray();
        if (components.Any(item => string.Equals((string?)item?["type"], componentType, StringComparison.Ordinal)))
            throw new GamePackageException($"Game object '{objectName}' already has a '{componentType}' component.");

        if (gameObject["components"] is null)
            gameObject["components"] = components;
        components.Add(component);
        WriteSceneAtomically(fullPath, packagePath, scene);
    }

    public static string CreateScript(string projectDirectory, string scriptPath, string template = "basic")
    {
        GameProject project = GameProjectService.LoadAndValidate(projectDirectory);
        string packagePath = NormalizeAssetOrScriptPath(scriptPath, "scripts", ".lua");
        string fullPath = ResolveProjectFile(project.RootDirectory, packagePath);
        if (File.Exists(fullPath))
            throw new IOException($"Script '{packagePath}' already exists.");
        if (!string.Equals(template, "basic", StringComparison.Ordinal))
            throw new ArgumentException($"Unknown script template '{template}'. Supported templates: basic.", nameof(template));

        string content = "function on_start(self)\nend\n\nfunction on_update(self, delta_time)\nend\n";
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        WriteTextAtomically(fullPath, content);
        GamePackageScriptRuntime? previousRuntime = project.Metadata.ScriptRuntime;
        project.Metadata.ScriptRuntime = new GamePackageScriptRuntime { Id = "lua", ApiVersion = 1 };
        try
        {
            SaveMetadata(project);
        }
        catch
        {
            File.Delete(fullPath);
            project.Metadata.ScriptRuntime = previousRuntime;
            throw;
        }

        return packagePath;
    }

    public static string AddAsset(string projectDirectory, string sourceFile, string? assetPath = null)
    {
        GameProject project = GameProjectService.LoadAndValidate(projectDirectory);
        string source = Path.GetFullPath(sourceFile);
        if (!File.Exists(source))
            throw new FileNotFoundException($"Asset source '{source}' does not exist.", source);
        if ((File.GetAttributes(source) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("Asset source cannot be a symbolic link or reparse point.");

        string relative = string.IsNullOrWhiteSpace(assetPath) ? Path.GetFileName(source) : assetPath;
        string packagePath = NormalizeAssetOrScriptPath(relative, "assets/common", null);
        string destination = ResolveProjectFile(project.RootDirectory, packagePath);
        if (File.Exists(destination))
            throw new IOException($"Asset '{packagePath}' already exists.");

        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        string temporaryPath = $"{destination}.{Guid.NewGuid():N}.tmp";
        try
        {
            File.Copy(source, temporaryPath);
            File.Move(temporaryPath, destination);
        }
        finally
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
        return packagePath;
    }

    public static (string OutputPath, int FileCount) Pack(string projectDirectory, string outputPath)
    {
        GameProject project = GameProjectService.LoadAndValidate(projectDirectory);
        string result = WritePackage(project, outputPath, "Package");
        return (result, project.Files.Count);
    }

    public static string Build(string projectDirectory, string target, string outputPath)
    {
        if (!string.Equals(target, "desktop", StringComparison.Ordinal))
            throw new GamePackageException($"Target '{target}' is not supported. Available targets: desktop.");

        GameProject project = GameProjectService.LoadAndValidate(projectDirectory);
        if (project.Files.Any(file => file.Kind == GamePackageFileKinds.Script))
            throw new GamePackageException("The desktop Player cannot execute Lua scripts; remove scripts or use pack to create a non-runnable content archive.");

        foreach (GameProjectFile file in project.Files.Where(file => file.Kind == GamePackageFileKinds.Content))
        {
            if (!file.PackagePath.StartsWith("content/common/", StringComparison.Ordinal) &&
                !file.PackagePath.StartsWith("content/desktop/", StringComparison.Ordinal))
            {
                throw new GamePackageException($"Desktop build cannot use target content '{file.PackagePath}'.");
            }
            string logicalPath = file.PackagePath.StartsWith("content/desktop/", StringComparison.Ordinal)
                ? file.PackagePath["content/desktop/".Length..]
                : file.PackagePath["content/common/".Length..];
            if (!logicalPath.StartsWith("Content/", StringComparison.Ordinal) ||
                !logicalPath.EndsWith(".xnb", StringComparison.OrdinalIgnoreCase))
            {
                throw new GamePackageException($"Desktop content must use the Content/ path and .xnb extension: '{file.PackagePath}'.");
            }
        }

        return WritePackage(project, outputPath, "Build");
    }

    private static string WritePackage(GameProject project, string outputPath, string operation)
    {
        string fullOutputPath = Path.GetFullPath(outputPath);
        string projectRoot = Path.TrimEndingDirectorySeparator(project.RootDirectory);
        if (fullOutputPath.StartsWith(projectRoot + Path.DirectorySeparatorChar, PathComparison()) ||
            string.Equals(fullOutputPath, projectRoot, PathComparison()))
        {
            throw new ArgumentException($"{operation} output must be outside the project directory.", nameof(outputPath));
        }
        if (!string.Equals(Path.GetExtension(fullOutputPath), ".m3dgame", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException($"{operation} output must use the .m3dgame extension.", nameof(outputPath));

        string? outputDirectory = Path.GetDirectoryName(fullOutputPath);
        if (string.IsNullOrEmpty(outputDirectory))
            throw new ArgumentException($"{operation} output must include a directory.", nameof(outputPath));
        Directory.CreateDirectory(outputDirectory);
        string temporaryPath = Path.Combine(outputDirectory, $".{Path.GetFileName(fullOutputPath)}.{Guid.NewGuid():N}.tmp");
        var sources = new List<GamePackageFileSource>();
        try
        {
            using (var destination = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                foreach (GameProjectFile file in project.Files)
                {
                    var source = new FileStream(file.FullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
                    sources.Add(new GamePackageFileSource(file.PackagePath, file.Kind, source));
                }
                GamePackageWriter.Write(destination, project.Metadata, sources);
            }
            File.Move(temporaryPath, fullOutputPath, overwrite: true);
            return fullOutputPath;
        }
        finally
        {
            foreach (GamePackageFileSource source in sources)
                source.Content.Dispose();
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }

    private static JsonObject ReadScene(string fullPath, string packagePath)
    {
        try
        {
            using FileStream stream = File.OpenRead(fullPath);
            GamePackageSceneValidator.Validate(stream, packagePath);
            stream.Position = 0;
            return JsonNode.Parse(stream)!.AsObject();
        }
        catch (JsonException exception)
        {
            throw new GamePackageException($"Scene '{packagePath}' does not contain valid JSON.", exception);
        }
    }

    private static void WriteSceneAtomically(string fullPath, string packagePath, JsonObject scene)
    {
        string temporaryPath = $"{fullPath}.{Guid.NewGuid():N}.tmp";
        try
        {
            File.WriteAllText(temporaryPath, scene.ToJsonString(JsonOptions));
            using (FileStream stream = File.OpenRead(temporaryPath))
                GamePackageSceneValidator.Validate(stream, packagePath);
            File.Move(temporaryPath, fullPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }

    private static JsonObject CreateComponent(string type) => type switch
    {
        "camera" => new JsonObject { ["type"] = "camera" },
        "firstPersonCamera" => new JsonObject { ["type"] = "firstPersonCamera" },
        "primitiveRenderer" => new JsonObject { ["type"] = "primitiveRenderer", ["primitive"] = "cube", ["color"] = "#FFFFFF" },
        "directionalLight" => new JsonObject { ["type"] = "directionalLight" },
        _ => throw new ArgumentException($"Unsupported component type '{type}'. Supported types: camera, firstPersonCamera, primitiveRenderer, directionalLight.", nameof(type))
    };

    private static int FindGameObjectIndex(JsonArray objects, string name, string scenePath)
    {
        int foundIndex = -1;
        for (int index = 0; index < objects.Count; index++)
        {
            if (!string.Equals((string?)objects[index]?["name"], name, StringComparison.Ordinal))
                continue;
            if (foundIndex >= 0)
                throw new GamePackageException($"Scene '{scenePath}' contains multiple objects named '{name}'; the object is ambiguous.");
            foundIndex = index;
        }

        if (foundIndex < 0)
            throw new GamePackageException($"Scene '{scenePath}' does not contain an object named '{name}'.");
        return foundIndex;
    }

    private static void ValidateVector(float[]? vector, string parameterName)
    {
        if (vector is not null && (vector.Length != 3 || vector.Any(value => !float.IsFinite(value))))
            throw new ArgumentException("Transform vectors must contain exactly three finite numbers.", parameterName);
    }

    private static JsonArray ToJsonArray(float[] vector) =>
        new(vector.Select(value => (JsonNode?)JsonValue.Create(value)).ToArray());

    private static string NormalizeSceneName(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            name.Contains('/') || name.Contains('\\') || name is "." or "..")
            throw new ArgumentException("Scene name must be a simple file name.", nameof(name));
        return Path.GetFileNameWithoutExtension(name).Trim();
    }

    private static string NormalizeScenePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("A scene path is required.", nameof(path));
        string normalized = path.Replace('\\', '/');
        if (!normalized.Contains('/'))
            normalized = $"scenes/{normalized}";
        if (!normalized.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            normalized += ".json";
        if (!normalized.StartsWith("scenes/", StringComparison.Ordinal))
            throw new ArgumentException("Scene path must be a scene name or a .json path under scenes/.", nameof(path));
        ValidatePackagePath(normalized);
        return normalized;
    }

    private static string NormalizeAssetOrScriptPath(string path, string requiredPrefix, string? requiredExtension)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("A project-relative path is required.", nameof(path));
        string normalized = path.Replace('\\', '/');
        if (!normalized.StartsWith(requiredPrefix + "/", StringComparison.Ordinal))
            normalized = $"{requiredPrefix}/{normalized}";
        ValidatePackagePath(normalized);
        if (requiredExtension is not null && !normalized.EndsWith(requiredExtension, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException($"Path must use the {requiredExtension} extension.", nameof(path));
        return normalized;
    }

    private static void ValidatePackagePath(string path)
    {
        if (path.StartsWith('/') || path.Contains('\\') || path.Contains(':') ||
            path.Any(character => char.IsControl(character)) ||
            path.Split('/').Any(segment => segment.Length == 0 || segment is "." or ".."))
        {
            throw new ArgumentException("Project-relative path contains an invalid segment.", nameof(path));
        }
    }

    private static string ResolveProjectFile(string projectRoot, string packagePath)
    {
        string fullPath = Path.GetFullPath(Path.Combine(projectRoot, packagePath.Replace('/', Path.DirectorySeparatorChar)));
        string prefix = Path.TrimEndingDirectorySeparator(projectRoot) + Path.DirectorySeparatorChar;
        if (!fullPath.StartsWith(prefix, PathComparison()))
            throw new ArgumentException("Path must stay within the project directory.", nameof(packagePath));
        return fullPath;
    }

    private static void SaveMetadata(GameProject project)
    {
        string temporaryPath = $"{project.ManifestPath}.{Guid.NewGuid():N}.tmp";
        try
        {
            File.WriteAllText(temporaryPath, JsonSerializer.Serialize(project.Metadata, JsonOptions));
            File.Move(temporaryPath, project.ManifestPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }

    private static void WriteTextAtomically(string path, string value)
    {
        string temporaryPath = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            File.WriteAllText(temporaryPath, value);
            File.Move(temporaryPath, path);
        }
        finally
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }

    private static void WriteJsonAtomically(string path, object value)
    {
        string temporaryPath = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            File.WriteAllText(temporaryPath, JsonSerializer.Serialize(value, JsonOptions));
            File.Move(temporaryPath, path);
        }
        finally
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }

    private static StringComparison PathComparison() =>
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
}
