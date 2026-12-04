using System.Security.Cryptography;
using System.Text.Json;
using Mono3DGameEngine.GamePackage;

namespace Mono3DGameEngine.GameStudio;

public sealed record GameAsset(string Id, string PackagePath, long SizeBytes, string Sha256);

public static class AssetCatalogService
{
    public const string CatalogFileName = ".m3d-asset-catalog.json";
    private const int CurrentFormatVersion = 1;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        MaxDepth = 32
    };

    public static GameAsset Import(string projectDirectory, string sourceFile, string assetPath)
    {
        if (string.IsNullOrWhiteSpace(sourceFile))
            throw new ArgumentException("An asset source file is required.", nameof(sourceFile));
        string source = Path.GetFullPath(sourceFile);
        if (!File.Exists(source))
            throw new FileNotFoundException($"Asset source '{source}' does not exist.", source);
        if ((File.GetAttributes(source) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("Asset source cannot be a symbolic link or reparse point.");

        string packagePath = NormalizeAssetPath(assetPath);
        GameProject project = GameProjectService.LoadAndValidate(projectDirectory);
        Validate(project);
        if (project.Files.Any(file => string.Equals(file.PackagePath, packagePath, StringComparison.OrdinalIgnoreCase)))
            throw new IOException($"Asset '{packagePath}' already exists.");

        string destination = ResolveProjectFile(project.RootDirectory, packagePath);
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        string temporaryPath = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
        bool installed = false;
        try
        {
            File.Copy(source, temporaryPath);
            GameAsset asset = CreateAsset(Guid.NewGuid().ToString("N"), packagePath, temporaryPath);
            File.Move(temporaryPath, destination);
            installed = true;

            List<GameAsset> assets = ReadCatalog(project.RootDirectory);
            assets.Add(asset);
            WriteCatalog(project.RootDirectory, assets, AddRedirects(project.RootDirectory));
            return asset;
        }
        catch
        {
            if (installed && File.Exists(destination))
                File.Delete(destination);
            throw;
        }
        finally
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }

    public static GameAsset Rename(string projectDirectory, string assetId, string newAssetPath)
    {
        if (!Guid.TryParseExact(assetId, "N", out _))
            throw new ArgumentException("Asset ID must be a 32-character GUID.", nameof(assetId));

        string newPackagePath = NormalizeAssetPath(newAssetPath);
        GameProject project = GameProjectService.LoadAndValidate(projectDirectory);
        Validate(project);
        List<GameAsset> assets = ReadCatalog(project.RootDirectory);
        GameAsset current = assets.SingleOrDefault(asset => string.Equals(asset.Id, assetId, StringComparison.Ordinal))
            ?? throw new KeyNotFoundException($"Asset '{assetId}' is not registered in the project catalog.");
        if (string.Equals(current.PackagePath, newPackagePath, StringComparison.Ordinal))
            return current;
        if (project.Files.Any(file => string.Equals(file.PackagePath, newPackagePath, StringComparison.OrdinalIgnoreCase)))
            throw new IOException($"Asset path '{newPackagePath}' is already in use.");

        string source = ResolveProjectFile(project.RootDirectory, current.PackagePath);
        string destination = ResolveProjectFile(project.RootDirectory, newPackagePath);
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        File.Move(source, destination);

        List<GameAsset> updatedAssets = assets
            .Select(asset => asset.Id == assetId
                ? asset with { PackagePath = newPackagePath }
                : asset)
            .ToList();
        Dictionary<string, string> redirects = AddRedirects(project.RootDirectory);
        redirects[current.PackagePath] = assetId;
        try
        {
            WriteCatalog(project.RootDirectory, updatedAssets, redirects);
        }
        catch (Exception catalogException)
        {
            try
            {
                File.Move(destination, source);
            }
            catch (Exception rollbackException)
            {
                throw new AggregateException(
                    "Asset catalog update failed and the asset rename could not be rolled back.",
                    catalogException,
                    rollbackException);
            }

            throw;
        }

        return updatedAssets.Single(asset => asset.Id == assetId);
    }

    public static string ResolvePath(string projectDirectory, string assetId)
    {
        if (!Guid.TryParseExact(assetId, "N", out _))
            throw new ArgumentException("Asset ID must be a 32-character GUID.", nameof(assetId));

        GameProject project = GameProjectService.LoadAndValidate(projectDirectory);
        Validate(project);
        GameAsset asset = ReadCatalog(project.RootDirectory)
            .SingleOrDefault(item => string.Equals(item.Id, assetId, StringComparison.Ordinal))
            ?? throw new KeyNotFoundException($"Asset '{assetId}' is not registered in the project catalog.");
        return asset.PackagePath;
    }

    public static bool TryResolveId(string projectDirectory, string assetPath, out string? assetId)
    {
        string packagePath = NormalizeAssetPath(assetPath);
        GameProject project = GameProjectService.LoadAndValidate(projectDirectory);
        Validate(project);
        List<GameAsset> assets = ReadCatalog(project.RootDirectory);
        GameAsset current = assets.SingleOrDefault(asset =>
            string.Equals(asset.PackagePath, packagePath, StringComparison.OrdinalIgnoreCase));
        if (current != null)
        {
            assetId = current.Id;
            return true;
        }

        string redirectedId = AddRedirects(project.RootDirectory)
            .Where(item => string.Equals(item.Key, packagePath, StringComparison.OrdinalIgnoreCase))
            .Select(item => item.Value)
            .SingleOrDefault();
        assetId = redirectedId;
        return redirectedId != null;
    }

    public static IReadOnlyList<GameAsset> Validate(string projectDirectory)
    {
        return Validate(GameProjectService.LoadAndValidate(projectDirectory));
    }

    internal static IReadOnlyList<GameAsset> Validate(GameProject project)
    {
        ArgumentNullException.ThrowIfNull(project);
        List<GameAsset> assets = ReadCatalog(project.RootDirectory);
        var filesByPath = project.Files.ToDictionary(file => file.PackagePath, StringComparer.OrdinalIgnoreCase);
        foreach (GameAsset asset in assets)
        {
            if (!filesByPath.TryGetValue(asset.PackagePath, out GameProjectFile file) || file.Kind != GamePackageFileKinds.Asset)
                throw new GamePackageException($"Catalog asset '{asset.Id}' points to missing or non-asset file '{asset.PackagePath}'.");

            GameAsset actual = CreateAsset(asset.Id, asset.PackagePath, file.FullPath);
            if (asset.SizeBytes != actual.SizeBytes || !string.Equals(asset.Sha256, actual.Sha256, StringComparison.Ordinal))
                throw new GamePackageException($"Catalog asset '{asset.Id}' does not match the contents of '{asset.PackagePath}'.");
        }

        return assets;
    }

    private static List<GameAsset> ReadCatalog(string projectRoot)
    {
        string catalogPath = Path.Combine(projectRoot, CatalogFileName);
        if (!File.Exists(catalogPath))
            return new List<GameAsset>();
        if ((File.GetAttributes(catalogPath) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("The asset catalog cannot be a symbolic link or reparse point.");

        try
        {
            using JsonDocument document = JsonDocument.Parse(File.ReadAllBytes(catalogPath), new JsonDocumentOptions { MaxDepth = 32 });
            ValidateNoDuplicateProperties(document.RootElement);
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                throw new GamePackageException("Asset catalog root must be an object.");
            foreach (JsonProperty property in root.EnumerateObject())
            {
                if (property.Name is not ("formatVersion" or "assets" or "redirects"))
                    throw new GamePackageException($"Asset catalog contains unsupported property '{property.Name}'.");
            }
            if (!root.TryGetProperty("formatVersion", out JsonElement version) ||
                version.GetInt32() != CurrentFormatVersion ||
                !root.TryGetProperty("assets", out JsonElement assetsElement) ||
                assetsElement.ValueKind != JsonValueKind.Array ||
                !root.TryGetProperty("redirects", out JsonElement redirectsElement) ||
                redirectsElement.ValueKind != JsonValueKind.Object)
            {
                throw new GamePackageException("Asset catalog has an unsupported or malformed format.");
            }

            List<GameAsset> assets = JsonSerializer.Deserialize<List<GameAsset>>(assetsElement.GetRawText(), JsonOptions)
                ?? throw new GamePackageException("Asset catalog assets list is null.");
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (GameAsset asset in assets)
            {
                if (asset == null || !Guid.TryParseExact(asset.Id, "N", out _) ||
                    asset.SizeBytes < 0 || !IsSha256(asset.Sha256))
                    throw new GamePackageException("Asset catalog contains an invalid asset record.");
                string normalizedPath = NormalizeAssetPath(asset.PackagePath);
                if (!string.Equals(normalizedPath, asset.PackagePath, StringComparison.Ordinal) ||
                    !ids.Add(asset.Id) || !paths.Add(asset.PackagePath))
                    throw new GamePackageException("Asset catalog contains duplicate IDs, duplicate paths, or non-normalized paths.");
            }

            ValidateRedirects(redirectsElement, ids);
            return assets;
        }
        catch (JsonException exception)
        {
            throw new GamePackageException("Asset catalog does not contain valid JSON.", exception, CatalogFileName);
        }
        catch (InvalidOperationException exception)
        {
            throw new GamePackageException("Asset catalog contains a value of an invalid type.", exception, CatalogFileName);
        }
    }

    private static Dictionary<string, string> AddRedirects(string projectRoot)
    {
        string catalogPath = Path.Combine(projectRoot, CatalogFileName);
        if (!File.Exists(catalogPath))
            return new Dictionary<string, string>(StringComparer.Ordinal);

        using JsonDocument document = JsonDocument.Parse(File.ReadAllBytes(catalogPath), new JsonDocumentOptions { MaxDepth = 32 });
        if (!document.RootElement.TryGetProperty("redirects", out JsonElement redirectsElement) ||
            redirectsElement.ValueKind != JsonValueKind.Object)
            return new Dictionary<string, string>(StringComparer.Ordinal);

        var redirects = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (JsonProperty property in redirectsElement.EnumerateObject())
        {
            string path = NormalizeAssetPath(property.Name);
            string? id = property.Value.GetString();
            if (!Guid.TryParseExact(id, "N", out _))
                throw new GamePackageException($"Asset catalog redirect for '{path}' has an invalid asset ID.");
            redirects.Add(path, id!);
        }

        return redirects;
    }

    private static void ValidateRedirects(JsonElement redirects, HashSet<string> assetIds)
    {
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (JsonProperty property in redirects.EnumerateObject())
        {
            string path = NormalizeAssetPath(property.Name);
            string? id = property.Value.ValueKind == JsonValueKind.String ? property.Value.GetString() : null;
            if (!string.Equals(path, property.Name, StringComparison.Ordinal) ||
                !paths.Add(path) || id == null || !assetIds.Contains(id))
                throw new GamePackageException($"Asset catalog redirect for '{property.Name}' is invalid or references an unknown asset.");
        }
    }

    private static void WriteCatalog(string projectRoot, IEnumerable<GameAsset> assets, Dictionary<string, string> redirects)
    {
        string destination = Path.Combine(projectRoot, CatalogFileName);
        string temporaryPath = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
        var document = new CatalogDocument
        {
            FormatVersion = CurrentFormatVersion,
            Assets = assets.OrderBy(asset => asset.PackagePath, StringComparer.Ordinal).ToList(),
            Redirects = new SortedDictionary<string, string>(redirects, StringComparer.Ordinal)
        };
        try
        {
            File.WriteAllText(temporaryPath, JsonSerializer.Serialize(document, JsonOptions));
            File.Move(temporaryPath, destination, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }

    private static GameAsset CreateAsset(string id, string packagePath, string fullPath)
    {
        using FileStream stream = File.OpenRead(fullPath);
        using SHA256 algorithm = SHA256.Create();
        return new GameAsset(id, packagePath, stream.Length,
            Convert.ToHexString(algorithm.ComputeHash(stream)).ToLowerInvariant());
    }

    private static string NormalizeAssetPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("An asset path is required.", nameof(path));

        if (path[0] is '/' or '\\' || path.Contains(':') || path.Any(char.IsControl))
            throw new ArgumentException("Asset path must be a safe project-relative path under assets/common/.", nameof(path));

        string normalized = path.Replace('\\', '/');
        if (!normalized.StartsWith("assets/common/", StringComparison.Ordinal))
            normalized = "assets/common/" + normalized;
        if (normalized.EndsWith('/') || normalized.Contains(':') || normalized.Any(char.IsControl) ||
            normalized.Split('/').Any(segment => segment.Length == 0 || segment is "." or ".."))
            throw new ArgumentException("Asset path must be a safe project-relative path under assets/common/.", nameof(path));
        return normalized;
    }

    private static string ResolveProjectFile(string projectRoot, string packagePath)
    {
        string fullPath = Path.GetFullPath(Path.Combine(projectRoot, packagePath.Replace('/', Path.DirectorySeparatorChar)));
        string prefix = Path.TrimEndingDirectorySeparator(projectRoot) + Path.DirectorySeparatorChar;
        StringComparison comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        if (!fullPath.StartsWith(prefix, comparison))
            throw new ArgumentException("Asset path must stay within the project directory.", nameof(packagePath));
        return fullPath;
    }

    private static bool IsSha256(string value) => value is { Length: 64 } &&
        value.All(character => character is >= '0' and <= '9' or >= 'a' and <= 'f');

    private static void ValidateNoDuplicateProperties(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (JsonProperty property in element.EnumerateObject())
            {
                if (!names.Add(property.Name))
                    throw new GamePackageException($"Asset catalog contains duplicate property '{property.Name}'.");
                ValidateNoDuplicateProperties(property.Value);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement child in element.EnumerateArray())
                ValidateNoDuplicateProperties(child);
        }
    }

    private sealed class CatalogDocument
    {
        public int FormatVersion { get; set; }
        public List<GameAsset> Assets { get; set; } = new();
        public SortedDictionary<string, string> Redirects { get; set; } = new(StringComparer.Ordinal);
    }
}
