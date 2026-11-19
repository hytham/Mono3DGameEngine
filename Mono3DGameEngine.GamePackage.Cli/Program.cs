using System.Text.Json;
using Mono3DGameEngine.GamePackage;

if (args.Length != 3 || !string.Equals(args[0], "pack", StringComparison.Ordinal))
{
    PrintUsage();
    return 2;
}

try
{
    Pack(args[1], args[2]);
    return 0;
}
catch (Exception exception) when (
    exception is ArgumentException or
    IOException or
    UnauthorizedAccessException or
    JsonException or
    GamePackageException)
{
    Console.Error.WriteLine($"Package creation failed: {exception.Message}");
    return 1;
}

static void Pack(string projectDirectory, string outputPath)
{
    string projectRoot = Path.GetFullPath(projectDirectory);
    if (!Directory.Exists(projectRoot))
        throw new DirectoryNotFoundException($"Project directory '{projectRoot}' does not exist.");
    if ((File.GetAttributes(projectRoot) & FileAttributes.ReparsePoint) != 0)
        throw new IOException("The project directory cannot be a symbolic link or reparse point.");

    string manifestPath = Path.Combine(projectRoot, "manifest.json");
    if (!File.Exists(manifestPath))
        throw new FileNotFoundException("The project directory must contain manifest.json.", manifestPath);

    string fullOutputPath = Path.GetFullPath(outputPath);
    if (IsWithinDirectory(fullOutputPath, projectRoot))
        throw new ArgumentException("The output package must be outside the project directory.", nameof(outputPath));
    if (!string.Equals(Path.GetExtension(fullOutputPath), ".m3dgame", StringComparison.OrdinalIgnoreCase))
        throw new ArgumentException("The output file must use the .m3dgame extension.", nameof(outputPath));

    GamePackageManifest metadata = ReadMetadata(manifestPath);
    List<PayloadFile> payloadFiles = EnumeratePayloads(projectRoot, manifestPath);

    string? outputDirectory = Path.GetDirectoryName(fullOutputPath);
    if (string.IsNullOrEmpty(outputDirectory))
        throw new ArgumentException("The output path must include a directory.", nameof(outputPath));
    Directory.CreateDirectory(outputDirectory);

    string temporaryPath = Path.Combine(
        outputDirectory,
        $".{Path.GetFileName(fullOutputPath)}.{Guid.NewGuid():N}.tmp");

    try
    {
        using (var destination = new FileStream(
                   temporaryPath,
                   FileMode.CreateNew,
                   FileAccess.Write,
                   FileShare.None))
        {
            GamePackageFileSource[] sources = payloadFiles
                .Select(file => new GamePackageFileSource(
                    file.PackagePath,
                    file.Kind,
                    new DeferredReadStream(file.FullPath)))
                .ToArray();
            try
            {
                GamePackageWriter.Write(destination, metadata, sources);
            }
            finally
            {
                foreach (GamePackageFileSource source in sources)
                    source.Content.Dispose();
            }
        }

        File.Move(temporaryPath, fullOutputPath, overwrite: true);
        Console.WriteLine($"Created {fullOutputPath} ({payloadFiles.Count} files).");
    }
    finally
    {
        if (File.Exists(temporaryPath))
            File.Delete(temporaryPath);
    }
}

static GamePackageManifest ReadMetadata(string manifestPath)
{
    using FileStream stream = File.OpenRead(manifestPath);
    using JsonDocument document = JsonDocument.Parse(
        stream,
        new JsonDocumentOptions { MaxDepth = 32 });

    JsonElement root = document.RootElement;
    ValidateNoDuplicateProperties(root);
    RequireProperties(
        root,
        "formatVersion",
        "game",
        "runtimeApi",
        "entryScene",
        "requiredCapabilities");
    ValidateAllowedProperties(
        root,
        "formatVersion",
        "game",
        "runtimeApi",
        "entryScene",
        "scriptRuntime",
        "requiredCapabilities",
        "files");

    ValidateObject(root.GetProperty("game"), new[] { "id", "title", "version" });
    ValidateObject(root.GetProperty("runtimeApi"), new[] { "minimum", "maximumExclusive" });

    if (root.TryGetProperty("scriptRuntime", out JsonElement scriptRuntime) &&
        scriptRuntime.ValueKind != JsonValueKind.Null)
    {
        ValidateObject(scriptRuntime, new[] { "id", "apiVersion" });
    }

    if (root.TryGetProperty("files", out JsonElement files) &&
        (files.ValueKind != JsonValueKind.Array || files.GetArrayLength() != 0))
    {
        throw new GamePackageException(
            "The project manifest's files property must be omitted or an empty array; the packer derives it.");
    }

    var options = new JsonSerializerOptions
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = false,
        MaxDepth = 32
    };

    GamePackageManifest metadata = JsonSerializer.Deserialize<GamePackageManifest>(
        root.GetRawText(),
        options) ?? throw new GamePackageException("The project manifest is empty or null.");

    if (metadata.Files is null || metadata.Files.Count != 0)
        throw new GamePackageException("The packer derives the project manifest's files list.");

    return metadata;
}

static List<PayloadFile> EnumeratePayloads(string projectRoot, string manifestPath)
{
    var result = new List<PayloadFile>();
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
            result.Add(new PayloadFile(
                entryPath,
                packagePath,
                GetFileKind(packagePath)));
        }
    }

    return result;
}

static string GetFileKind(string path)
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

static void ValidateObject(JsonElement element, string[] allowedProperties)
{
    if (element.ValueKind != JsonValueKind.Object)
        throw new GamePackageException("Project manifest sections must be JSON objects.");
    ValidateAllowedProperties(element, allowedProperties);
    RequireProperties(element, allowedProperties);
}

static void ValidateAllowedProperties(JsonElement element, params string[] allowedProperties)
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

static void RequireProperties(JsonElement element, params string[] properties)
{
    if (element.ValueKind != JsonValueKind.Object)
        throw new GamePackageException("The project manifest root and metadata sections must be JSON objects.");

    foreach (string property in properties)
    {
        if (!element.TryGetProperty(property, out _))
            throw new GamePackageException($"The project manifest is missing required property '{property}'.");
    }
}

static void ValidateNoDuplicateProperties(JsonElement element)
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

static bool IsWithinDirectory(string path, string directory)
{
    string directoryPrefix = Path.TrimEndingDirectorySeparator(directory) + Path.DirectorySeparatorChar;
    return path.StartsWith(directoryPrefix, PathComparison()) ||
        string.Equals(path, Path.TrimEndingDirectorySeparator(directory), PathComparison());
}

static void PrintUsage()
{
    Console.Error.WriteLine("Usage: m3dgame pack <project-directory> <output.m3dgame>");
    Console.Error.WriteLine("The project directory contains manifest.json and package payload files.");
}

static StringComparison PathComparison() =>
    OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

sealed record PayloadFile(string FullPath, string PackagePath, string Kind);

sealed class DeferredReadStream : Stream
{
    private readonly string _path;
    private FileStream? _stream;
    private bool _disposed;

    public DeferredReadStream(string path)
    {
        _path = path;
    }

    public override bool CanRead => !_disposed;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException();
    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    public override int Read(byte[] buffer, int offset, int count)
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(DeferredReadStream));
        _stream ??= File.OpenRead(_path);
        return _stream.Read(buffer, offset, count);
    }

    public override void Flush() => throw new NotSupportedException();
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _disposed = true;
            _stream?.Dispose();
        }
        base.Dispose(disposing);
    }
}
