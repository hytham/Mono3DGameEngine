using System;
using System.Collections.Generic;
using System.IO;
using Mono3DGameEngine.GamePackage;

internal sealed class DesktopPackageContentMount : IDisposable
{
    private readonly string _temporaryRoot;
    private bool _disposed;

    private DesktopPackageContentMount(string temporaryRoot)
    {
        _temporaryRoot = temporaryRoot;
        ContentRootDirectory = Path.Combine(temporaryRoot, "Content");
    }

    public string ContentRootDirectory { get; }

    public static DesktopPackageContentMount Create(GamePackageReader package, string target)
    {
        ArgumentNullException.ThrowIfNull(package);
        if (!string.Equals(target, "desktop", StringComparison.Ordinal))
            throw new ArgumentException("The Desktop Player mounts the 'desktop' content target.", nameof(target));

        var selectedFiles = new Dictionary<string, SelectedContentFile>(StringComparer.OrdinalIgnoreCase);
        foreach (GamePackageFile file in package.Manifest.Files)
        {
            if (!string.Equals(file.Kind, GamePackageFileKinds.Content, StringComparison.Ordinal))
                continue;

            if (!TryGetLogicalPath(file.Path, target, out string logicalPath, out int priority))
                continue;

            if (!logicalPath!.StartsWith("Content/", StringComparison.Ordinal) ||
                !logicalPath.EndsWith(".xnb", StringComparison.OrdinalIgnoreCase))
            {
                throw new GamePackageException(
                    $"Desktop content must use the Content/ path and .xnb extension: '{file.Path}'.");
            }

            if (selectedFiles.TryGetValue(logicalPath, out SelectedContentFile existing))
            {
                if (priority == existing.Priority)
                    throw new GamePackageException($"Multiple package files map to desktop content path '{logicalPath}'.");
                if (priority < existing.Priority)
                    continue;
            }

            selectedFiles[logicalPath] = new SelectedContentFile(file.Path, priority);
        }

        string temporaryRoot = Path.Combine(
            Path.GetTempPath(),
            "Mono3DGameEngine",
            $"package-{Guid.NewGuid():N}");
        string contentRoot = Path.Combine(temporaryRoot, "Content");
        bool mounted = false;
        try
        {
            Directory.CreateDirectory(contentRoot);

            foreach ((string logicalPath, SelectedContentFile selected) in selectedFiles)
            {
                string destinationPath = Path.GetFullPath(
                    Path.Combine(contentRoot, logicalPath["Content/".Length..]));
                string contentRootPrefix = Path.TrimEndingDirectorySeparator(contentRoot) + Path.DirectorySeparatorChar;
                if (!destinationPath.StartsWith(contentRootPrefix, PathComparison))
                    throw new GamePackageException($"Desktop content path '{logicalPath}' escapes its mount directory.");

                Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
                using Stream source = package.OpenRead(selected.PackagePath);
                using var destination = new FileStream(
                    destinationPath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None);
                source.CopyTo(destination);
            }

            mounted = true;
            return new DesktopPackageContentMount(temporaryRoot);
        }
        finally
        {
            if (!mounted && Directory.Exists(temporaryRoot))
                Directory.Delete(temporaryRoot, recursive: true);
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        Directory.Delete(_temporaryRoot, recursive: true);
    }

    private static bool TryGetLogicalPath(
        string packagePath,
        string target,
        out string logicalPath,
        out int priority)
    {
        const string prefix = "content/";
        int targetEnd = packagePath.IndexOf('/', prefix.Length);
        string pathTarget = packagePath[prefix.Length..targetEnd];
        if (pathTarget == target)
        {
            logicalPath = packagePath[(targetEnd + 1)..];
            priority = 2;
            return true;
        }

        if (pathTarget == "common")
        {
            logicalPath = packagePath[(targetEnd + 1)..];
            priority = 1;
            return true;
        }

        logicalPath = null;
        priority = 0;
        return false;
    }

    private static StringComparison PathComparison =>
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    private sealed record SelectedContentFile(string PackagePath, int Priority);
}
