namespace Mono3DGameEngine.GamePackage;

internal static class GamePackagePath
{
    public static string Validate(string? path)
    {
        if (string.IsNullOrEmpty(path) ||
            path[0] == '/' ||
            path.Contains('\\'))
        {
            throw new GamePackageException("Package paths must be non-empty relative paths using '/'.");
        }

        foreach (char character in path)
        {
            if (char.IsControl(character) || character == ':')
                throw new GamePackageException($"Package path '{path}' contains a forbidden character.");
        }

        string[] segments = path.Split('/');
        if (segments.Any(segment => segment.Length == 0 || segment is "." or ".."))
            throw new GamePackageException($"Package path '{path}' contains an invalid segment.");

        return path;
    }

    public static string ValidateDirectory(string path)
    {
        if (!path.EndsWith("/", StringComparison.Ordinal))
            throw new GamePackageException($"Invalid ZIP directory entry '{path}'.");

        return Validate(path[..^1]);
    }
}
