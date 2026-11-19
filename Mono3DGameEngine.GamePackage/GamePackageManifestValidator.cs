using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;

namespace Mono3DGameEngine.GamePackage;

public static class GamePackageManifestValidator
{
    private static readonly Regex IdentifierPattern = new(
        "^[a-z0-9]+(?:[.-][a-z0-9]+)*$",
        RegexOptions.CultureInvariant);
    private static readonly Regex HashPattern = new(
        "^[0-9a-f]{64}$",
        RegexOptions.CultureInvariant);
    private static readonly Regex SemanticVersionPattern = new(
        "^(0|[1-9][0-9]*)\\.(0|[1-9][0-9]*)\\.(0|[1-9][0-9]*)" +
        "(?:-([0-9A-Za-z-]+(?:\\.[0-9A-Za-z-]+)*))?" +
        "(?:\\+([0-9A-Za-z-]+(?:\\.[0-9A-Za-z-]+)*))?$",
        RegexOptions.CultureInvariant);

    public static void Validate(GamePackageManifest manifest)
    {
        ValidateMetadata(manifest);

        if (manifest.Files is null)
            throw new GamePackageException("The manifest files list is required.");

        var filesByPath = new Dictionary<string, GamePackageFile>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in manifest.Files)
        {
            if (file is null)
                throw new GamePackageException("The manifest contains a null file entry.");

            var path = ValidateFilePath(file.Path, file.Kind);
            if (file.SizeBytes < 0)
                throw new GamePackageException($"File '{path}' has a negative size.");
            if (file.Sha256 is null || !HashPattern.IsMatch(file.Sha256))
                throw new GamePackageException($"File '{path}' must have a lowercase SHA-256 digest.");
            if (!filesByPath.TryAdd(path, file))
                throw new GamePackageException($"The manifest contains a duplicate path '{path}'.");
        }

        if (!filesByPath.TryGetValue(manifest.EntryScene, out var entryScene) ||
            !string.Equals(entryScene.Path, manifest.EntryScene, StringComparison.Ordinal) ||
            !string.Equals(entryScene.Kind, GamePackageFileKinds.Scene, StringComparison.Ordinal))
        {
            throw new GamePackageException("The entry scene must name a listed scene file.");
        }

        bool containsScripts = manifest.Files.Any(
            file => string.Equals(file.Kind, GamePackageFileKinds.Script, StringComparison.Ordinal));
        if (containsScripts && manifest.ScriptRuntime is null)
            throw new GamePackageException("A scriptRuntime declaration is required when the package contains scripts.");

        if (manifest.ScriptRuntime is not null &&
            (!string.Equals(manifest.ScriptRuntime.Id, "lua", StringComparison.Ordinal) ||
             manifest.ScriptRuntime.ApiVersion <= 0))
        {
            throw new GamePackageException("V1 supports the Lua script runtime with a positive apiVersion.");
        }
    }

    public static bool IsRuntimeApiVersionCompatible(
        GamePackageRuntimeApi requirement,
        string runtimeVersion)
    {
        ArgumentNullException.ThrowIfNull(requirement);
        if (!TryParseSemanticVersion(requirement.Minimum, out SemanticVersion minimum) ||
            !TryParseSemanticVersion(runtimeVersion, out SemanticVersion current))
        {
            return false;
        }

        if (CompareSemanticVersions(current, minimum) < 0)
            return false;

        return requirement.MaximumExclusive is null ||
            (TryParseSemanticVersion(requirement.MaximumExclusive, out SemanticVersion maximum) &&
             CompareSemanticVersions(current, maximum) < 0);
    }

    internal static void ValidateMetadata(GamePackageManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);

        if (manifest.FormatVersion != 1)
            throw new GamePackageException($"Unsupported game package format version '{manifest.FormatVersion}'.");
        if (manifest.Game is null)
            throw new GamePackageException("The manifest game metadata is required.");
        if (!IsReverseDnsId(manifest.Game.Id))
            throw new GamePackageException("game.id must be a lowercase reverse-DNS identifier.");
        if (string.IsNullOrWhiteSpace(manifest.Game.Title))
            throw new GamePackageException("game.title is required.");
        if (!TryParseSemanticVersion(manifest.Game.Version, out _))
            throw new GamePackageException("game.version must be a valid SemVer 2.0.0 version.");

        if (manifest.RuntimeApi is null ||
            !TryParseSemanticVersion(manifest.RuntimeApi.Minimum, out var minimum))
        {
            throw new GamePackageException("runtimeApi.minimum must be a valid SemVer 2.0.0 version.");
        }

        if (manifest.RuntimeApi.MaximumExclusive is not null)
        {
            if (!TryParseSemanticVersion(manifest.RuntimeApi.MaximumExclusive, out var maximum) ||
                CompareSemanticVersions(minimum, maximum) >= 0)
            {
                throw new GamePackageException(
                    "runtimeApi.maximumExclusive must be a valid version greater than runtimeApi.minimum.");
            }
        }

        _ = GamePackagePath.Validate(manifest.EntryScene);

        if (manifest.RequiredCapabilities is null)
            throw new GamePackageException("requiredCapabilities must be a list.");

        var capabilities = new HashSet<string>(StringComparer.Ordinal);
        foreach (var capability in manifest.RequiredCapabilities)
        {
            if (capability is null || !IdentifierPattern.IsMatch(capability))
                throw new GamePackageException("Required capabilities must be lowercase identifiers.");
            if (!capabilities.Add(capability))
                throw new GamePackageException($"Duplicate required capability '{capability}'.");
        }
    }

    internal static string ValidateFilePath(string? path, string? kind)
    {
        string normalizedPath = GamePackagePath.Validate(path);
        if (string.Equals(normalizedPath, "manifest.json", StringComparison.OrdinalIgnoreCase))
            throw new GamePackageException("The manifest cannot list itself as a payload file.");
        if (!IsKnownKind(kind))
            throw new GamePackageException($"File '{normalizedPath}' has unsupported kind '{kind}'.");
        if (!MatchesKindPath(kind!, normalizedPath))
            throw new GamePackageException(
                $"File '{normalizedPath}' is not in a valid location for kind '{kind}'.");

        return normalizedPath;
    }

    internal static bool IsValidTargetIdentifier(string? value) =>
        value == "common" || (value is not null && IdentifierPattern.IsMatch(value));

    private static bool IsReverseDnsId(string? value)
    {
        if (string.IsNullOrEmpty(value) || value != value.ToLowerInvariant())
            return false;

        var labels = value.Split('.');
        return labels.Length >= 2 &&
            labels.All(label =>
                label.Length > 0 &&
                label[0] != '-' &&
                label[^1] != '-' &&
                label.All(character =>
                    (character >= 'a' && character <= 'z') ||
                    (character >= '0' && character <= '9') ||
                    character == '-'));
    }

    private static bool IsKnownKind(string? kind)
    {
        return kind is GamePackageFileKinds.Scene
            or GamePackageFileKinds.Script
            or GamePackageFileKinds.Asset
            or GamePackageFileKinds.Content
            or GamePackageFileKinds.Data;
    }

    private static bool MatchesKindPath(string kind, string path)
    {
        return kind switch
        {
            GamePackageFileKinds.Scene => path.StartsWith("scenes/", StringComparison.Ordinal),
            GamePackageFileKinds.Script =>
                path.StartsWith("scripts/", StringComparison.Ordinal) &&
                path.EndsWith(".lua", StringComparison.Ordinal),
            GamePackageFileKinds.Asset => path.StartsWith("assets/common/", StringComparison.Ordinal),
            GamePackageFileKinds.Content => HasContentTarget(path),
            GamePackageFileKinds.Data => true,
            _ => false
        };
    }

    private static bool HasContentTarget(string path)
    {
        const string prefix = "content/";
        if (!path.StartsWith(prefix, StringComparison.Ordinal))
            return false;

        int targetEnd = path.IndexOf('/', prefix.Length);
        if (targetEnd < 0 || targetEnd == path.Length - 1)
            return false;

        string target = path[prefix.Length..targetEnd];
        return target == "common" || IdentifierPattern.IsMatch(target);
    }

    private static bool TryParseSemanticVersion(string? value, out SemanticVersion version)
    {
        version = default;
        if (value is null)
            return false;

        var match = SemanticVersionPattern.Match(value);
        if (!match.Success)
            return false;

        string[] prerelease = match.Groups[4].Success
            ? match.Groups[4].Value.Split('.')
            : Array.Empty<string>();

        if (prerelease.Any(identifier =>
                identifier.Length > 1 &&
                identifier[0] == '0' &&
                identifier.All(character => character >= '0' && character <= '9')))
        {
            return false;
        }

        version = new SemanticVersion(
            BigInteger.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture),
            BigInteger.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture),
            BigInteger.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture),
            prerelease);
        return true;
    }

    private static int CompareSemanticVersions(SemanticVersion left, SemanticVersion right)
    {
        int result = left.Major.CompareTo(right.Major);
        if (result != 0) return result;
        result = left.Minor.CompareTo(right.Minor);
        if (result != 0) return result;
        result = left.Patch.CompareTo(right.Patch);
        if (result != 0) return result;

        if (left.Prerelease.Length == 0 || right.Prerelease.Length == 0)
        {
            if (left.Prerelease.Length == right.Prerelease.Length) return 0;
            return left.Prerelease.Length == 0 ? 1 : -1;
        }

        int sharedCount = Math.Min(left.Prerelease.Length, right.Prerelease.Length);
        for (int index = 0; index < sharedCount; index++)
        {
            string leftIdentifier = left.Prerelease[index];
            string rightIdentifier = right.Prerelease[index];
            bool leftNumeric = IsNumericIdentifier(leftIdentifier);
            bool rightNumeric = IsNumericIdentifier(rightIdentifier);

            if (leftNumeric && rightNumeric)
            {
                result = BigInteger.Parse(leftIdentifier, CultureInfo.InvariantCulture)
                    .CompareTo(BigInteger.Parse(rightIdentifier, CultureInfo.InvariantCulture));
            }
            else if (leftNumeric != rightNumeric)
            {
                result = leftNumeric ? -1 : 1;
            }
            else
            {
                result = string.CompareOrdinal(leftIdentifier, rightIdentifier);
            }

            if (result != 0) return result;
        }

        return left.Prerelease.Length.CompareTo(right.Prerelease.Length);
    }

    private static bool IsNumericIdentifier(string value) =>
        value.All(character => character >= '0' && character <= '9');

    private readonly record struct SemanticVersion(
        BigInteger Major,
        BigInteger Minor,
        BigInteger Patch,
        string[] Prerelease);
}
