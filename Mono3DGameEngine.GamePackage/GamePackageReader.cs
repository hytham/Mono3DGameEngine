using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

namespace Mono3DGameEngine.GamePackage;

public sealed class GamePackageReader : IDisposable
{
    private readonly ZipArchive _archive;
    private readonly Stream _packageStream;
    private readonly bool _leaveOpen;
    private readonly Dictionary<string, ZipArchiveEntry> _entries;
    private readonly Dictionary<string, GamePackageFile> _files;
    private bool _disposed;

    private GamePackageReader(
        ZipArchive archive,
        Stream packageStream,
        bool leaveOpen,
        GamePackageManifest manifest,
        Dictionary<string, ZipArchiveEntry> entries,
        Dictionary<string, GamePackageFile> files)
    {
        _archive = archive;
        _packageStream = packageStream;
        _leaveOpen = leaveOpen;
        Manifest = manifest;
        _entries = entries;
        _files = files;
    }

    public GamePackageManifest Manifest { get; }

    /// <summary>
    /// Opens and fully validates a package. The input stream must remain
    /// unchanged until this reader is disposed.
    /// </summary>
    public static GamePackageReader Open(
        Stream packageStream,
        GamePackageLimits? limits = null,
        bool leaveOpen = false)
    {
        ArgumentNullException.ThrowIfNull(packageStream);
        limits ??= GamePackageLimits.Default;

        if (!packageStream.CanRead || !packageStream.CanSeek)
            throw new ArgumentException("Game package streams must be readable and seekable.", nameof(packageStream));
        if (packageStream.Position != 0)
            throw new ArgumentException("Game package streams must be positioned at the beginning.", nameof(packageStream));
        if (packageStream.Length > limits.MaxArchiveBytes)
            throw new GamePackageException("The game package exceeds the configured archive size limit.");

        ZipArchive? archive = null;
        bool opened = false;
        try
        {
            archive = new ZipArchive(packageStream, ZipArchiveMode.Read, leaveOpen: true);
            var actualEntries = IndexArchiveEntries(archive, limits);
            if (!actualEntries.TryGetValue("manifest.json", out ZipArchiveEntry? manifestEntry))
                throw new GamePackageException("The package is missing its root manifest.json entry.");
            if (!string.Equals(manifestEntry.FullName, "manifest.json", StringComparison.Ordinal))
                throw new GamePackageException("The package manifest must be named exactly 'manifest.json'.");
            if (manifestEntry.Length > limits.MaxManifestBytes)
                throw new GamePackageException("The package manifest exceeds the configured size limit.");

            GamePackageManifest manifest;
            using (Stream manifestStream = manifestEntry.Open())
            {
                manifest = GamePackageJson.DeserializeManifest(
                    ReadBounded(manifestStream, limits.MaxManifestBytes));
            }

            GamePackageManifestValidator.Validate(manifest);

            var declaredFiles = new Dictionary<string, GamePackageFile>(StringComparer.OrdinalIgnoreCase);
            foreach (GamePackageFile file in manifest.Files)
                declaredFiles.Add(file.Path, file);

            if (actualEntries.Count - 1 != declaredFiles.Count)
                throw new GamePackageException("The archive contains missing or unlisted payload files.");

            long totalDeclaredBytes = 0;
            foreach (GamePackageFile file in manifest.Files)
            {
                if (!actualEntries.TryGetValue(file.Path, out ZipArchiveEntry? entry))
                    throw new GamePackageException($"The package is missing listed file '{file.Path}'.");
                if (!string.Equals(entry.FullName, file.Path, StringComparison.Ordinal))
                    throw new GamePackageException($"Archive path '{entry.FullName}' does not match manifest path '{file.Path}'.");
                if (entry.Length != file.SizeBytes)
                    throw new GamePackageException($"File '{file.Path}' has an unexpected uncompressed size.");
                if (entry.Length > limits.MaxEntryBytes)
                    throw new GamePackageException($"File '{file.Path}' exceeds the configured entry size limit.");

                totalDeclaredBytes = checked(totalDeclaredBytes + entry.Length);
                if (totalDeclaredBytes > limits.MaxTotalUncompressedBytes)
                    throw new GamePackageException("The package exceeds the configured total uncompressed size limit.");
            }

            VerifyPayloads(manifest.Files, actualEntries, limits);
            actualEntries.Remove("manifest.json");

            var reader = new GamePackageReader(
                archive,
                packageStream,
                leaveOpen,
                manifest,
                actualEntries,
                declaredFiles);
            opened = true;
            return reader;
        }
        catch (GamePackageException)
        {
            throw;
        }
        catch (Exception exception) when (
            exception is JsonException or IOException or OverflowException)
        {
            throw new GamePackageException("The game package is invalid or could not be read.", exception);
        }
        finally
        {
            if (!opened)
            {
                archive?.Dispose();
                if (!leaveOpen)
                    packageStream.Dispose();
            }
        }
    }

    public Stream OpenRead(string path)
    {
        ThrowIfDisposed();
        string normalizedPath = GamePackagePath.Validate(path);
        if (!_entries.TryGetValue(normalizedPath, out ZipArchiveEntry? entry))
            throw new FileNotFoundException($"The package does not contain '{normalizedPath}'.", normalizedPath);

        return entry.Open();
    }

    public bool TryResolveContentPath(string logicalPath, string target, out string? packagePath)
    {
        ThrowIfDisposed();
        string normalizedPath = GamePackagePath.Validate(logicalPath);
        if (normalizedPath.StartsWith("content/", StringComparison.Ordinal))
            throw new GamePackageException("A logical content path must not include the content target prefix.");
        if (!GamePackageManifestValidator.IsValidTargetIdentifier(target))
            throw new GamePackageException($"Invalid content target '{target}'.");

        if (target != "common")
        {
            string targetPath = $"content/{target}/{normalizedPath}";
            if (TryGetContentFile(targetPath, out packagePath))
            {
                return true;
            }
        }

        string commonPath = $"content/common/{normalizedPath}";
        if (TryGetContentFile(commonPath, out packagePath))
            return true;

        return false;
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _archive.Dispose();
        if (!_leaveOpen)
            _packageStream.Dispose();
    }

    private static Dictionary<string, ZipArchiveEntry> IndexArchiveEntries(
        ZipArchive archive,
        GamePackageLimits limits)
    {
        var archivePaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var entries = new Dictionary<string, ZipArchiveEntry>(StringComparer.OrdinalIgnoreCase);
        if (archive.Entries.Count > limits.MaxEntries)
            throw new GamePackageException("The package exceeds the configured entry count limit.");

        foreach (ZipArchiveEntry entry in archive.Entries)
        {
            bool isDirectory = entry.FullName.EndsWith("/", StringComparison.Ordinal);
            string path = isDirectory
                ? GamePackagePath.ValidateDirectory(entry.FullName)
                : GamePackagePath.Validate(entry.FullName);

            if (!archivePaths.Add(path))
                throw new GamePackageException($"The archive contains a duplicate path '{path}'.");

            ValidateEntryType(entry, isDirectory);
            if (isDirectory)
                continue;

            if (!entries.TryAdd(path, entry))
                throw new GamePackageException($"The archive contains a duplicate path '{path}'.");
        }

        return entries;
    }

    private static void ValidateEntryType(ZipArchiveEntry entry, bool isDirectory)
    {
        const int unixFileTypeMask = 0xF000;
        const int unixDirectoryType = 0x4000;
        const int unixRegularFileType = 0x8000;
        int unixFileType = (entry.ExternalAttributes >> 16) & unixFileTypeMask;

        if (unixFileType != 0 &&
            unixFileType != (isDirectory ? unixDirectoryType : unixRegularFileType))
        {
            throw new GamePackageException($"Archive entry '{entry.FullName}' is not a regular file or directory.");
        }
    }

    private static void VerifyPayloads(
        IReadOnlyList<GamePackageFile> files,
        IReadOnlyDictionary<string, ZipArchiveEntry> entries,
        GamePackageLimits limits)
    {
        byte[] buffer = new byte[81920];
        long totalBytesRead = 0;

        foreach (GamePackageFile file in files)
        {
            ZipArchiveEntry entry = entries[file.Path];
            using Stream content = entry.Open();
            using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            long fileBytesRead = 0;

            while (true)
            {
                int bytesRead = content.Read(buffer, 0, buffer.Length);
                if (bytesRead == 0)
                    break;

                fileBytesRead = checked(fileBytesRead + bytesRead);
                totalBytesRead = checked(totalBytesRead + bytesRead);
                if (fileBytesRead > file.SizeBytes || fileBytesRead > limits.MaxEntryBytes)
                    throw new GamePackageException($"File '{file.Path}' exceeds its declared or configured size.");
                if (totalBytesRead > limits.MaxTotalUncompressedBytes)
                    throw new GamePackageException("The package exceeds the configured total uncompressed size limit.");

                hash.AppendData(buffer, 0, bytesRead);
            }

            if (fileBytesRead != file.SizeBytes)
                throw new GamePackageException($"File '{file.Path}' has an unexpected uncompressed size.");

            byte[] expectedHash = Convert.FromHexString(file.Sha256);
            byte[] actualHash = hash.GetHashAndReset();
            if (!CryptographicOperations.FixedTimeEquals(expectedHash, actualHash))
                throw new GamePackageException($"File '{file.Path}' failed its SHA-256 integrity check.");
        }
    }

    private static byte[] ReadBounded(Stream source, long maxBytes)
    {
        using var buffer = new MemoryStream();
        byte[] chunk = new byte[81920];
        long bytesReadTotal = 0;

        while (true)
        {
            int bytesRead = source.Read(chunk, 0, chunk.Length);
            if (bytesRead == 0)
                break;

            bytesReadTotal = checked(bytesReadTotal + bytesRead);
            if (bytesReadTotal > maxBytes)
                throw new GamePackageException("The decompressed package manifest exceeds the configured size limit.");
            buffer.Write(chunk, 0, bytesRead);
        }

        return buffer.ToArray();
    }

    private bool TryGetContentFile(string path, out string? actualPath)
    {
        if (_files.TryGetValue(path, out GamePackageFile? file) &&
            string.Equals(file.Kind, GamePackageFileKinds.Content, StringComparison.Ordinal))
        {
            actualPath = file.Path;
            return true;
        }

        actualPath = null;
        return false;
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(GamePackageReader));
    }
}
