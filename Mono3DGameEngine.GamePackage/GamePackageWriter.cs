using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

namespace Mono3DGameEngine.GamePackage;

public static class GamePackageWriter
{
    private static readonly DateTimeOffset CanonicalTimestamp =
        new(1980, 1, 1, 0, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// Writes a deterministic ZIP package. Seekable payload streams must be
    /// positioned at the beginning and remain owned by the caller.
    /// </summary>
    public static GamePackageManifest Write(
        Stream destination,
        GamePackageManifest metadata,
        IEnumerable<GamePackageFileSource> payloadFiles,
        GamePackageLimits? limits = null,
        bool leaveOpen = true)
    {
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentNullException.ThrowIfNull(metadata);
        ArgumentNullException.ThrowIfNull(payloadFiles);
        limits ??= GamePackageLimits.Default;

        if (!destination.CanWrite || !destination.CanSeek)
            throw new ArgumentException("The package destination must be writable and seekable.", nameof(destination));
        if (destination.Position != 0 || destination.Length != 0)
            throw new ArgumentException("The package destination must be empty and positioned at the beginning.", nameof(destination));
        if (metadata.Files is null || metadata.Files.Count != 0)
            throw new GamePackageException("The writer derives manifest.files from the supplied payload files.");

        GamePackageManifestValidator.ValidateMetadata(metadata);

        var files = new List<GamePackageFileSource>();
        foreach (GamePackageFileSource? file in payloadFiles)
        {
            if (file is null)
                throw new GamePackageException("The payload list contains a null file source.");
            if (files.Count + 1 >= limits.MaxEntries)
                throw new GamePackageException("The package exceeds the configured entry count limit.");
            files.Add(file);
        }

        var sourcePaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var sourceStreams = new HashSet<Stream>(ReferenceEqualityComparer.Instance);
        foreach (GamePackageFileSource file in files)
        {
            string path = GamePackageManifestValidator.ValidateFilePath(file.Path, file.Kind);
            if (!sourcePaths.Add(path))
                throw new GamePackageException($"The payload list contains a duplicate path '{path}'.");
            if (!file.Content.CanRead)
                throw new ArgumentException($"The payload stream for '{path}' is not readable.", nameof(payloadFiles));
            if (file.Content.CanSeek && file.Content.Position != 0)
                throw new ArgumentException($"The payload stream for '{path}' must be positioned at the beginning.", nameof(payloadFiles));
            if (!sourceStreams.Add(file.Content))
                throw new ArgumentException("Each payload file must use a distinct input stream.", nameof(payloadFiles));
            if (ReferenceEquals(file.Content, destination))
                throw new ArgumentException("The package destination cannot also be a payload stream.", nameof(payloadFiles));
        }

        var output = new BoundedWriteStream(destination, limits.MaxArchiveBytes);
        try
        {
            var manifestFiles = new List<GamePackageFile>(files.Count);
            long totalBytesRead = 0;

            using (var archive = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
            {
                foreach (GamePackageFileSource source in files.OrderBy(
                             file => file.Path,
                             StringComparer.Ordinal))
                {
                    ZipArchiveEntry entry = archive.CreateEntry(source.Path, CompressionLevel.Optimal);
                    entry.LastWriteTime = CanonicalTimestamp;

                    using Stream entryStream = entry.Open();
                    using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                    long fileBytesRead = CopyAndHash(
                        source.Content,
                        entryStream,
                        hash,
                        source.Path,
                        limits,
                        ref totalBytesRead);

                    manifestFiles.Add(new GamePackageFile
                    {
                        Path = source.Path,
                        Kind = source.Kind,
                        SizeBytes = fileBytesRead,
                        Sha256 = Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant()
                    });
                }

                GamePackageManifest manifest = CopyMetadata(metadata, manifestFiles);
                GamePackageManifestValidator.Validate(manifest);

                byte[] manifestBytes = JsonSerializer.SerializeToUtf8Bytes(manifest, GamePackageJson.Options);
                if (manifestBytes.Length > limits.MaxManifestBytes)
                    throw new GamePackageException("The generated manifest exceeds the configured size limit.");

                ZipArchiveEntry manifestEntry = archive.CreateEntry("manifest.json", CompressionLevel.Optimal);
                manifestEntry.LastWriteTime = CanonicalTimestamp;
                using Stream manifestStream = manifestEntry.Open();
                manifestStream.Write(manifestBytes, 0, manifestBytes.Length);

                return manifest;
            }
        }
        finally
        {
            if (!leaveOpen)
                destination.Dispose();
        }
    }

    private static long CopyAndHash(
        Stream source,
        Stream destination,
        IncrementalHash hash,
        string path,
        GamePackageLimits limits,
        ref long totalBytesRead)
    {
        byte[] buffer = new byte[81920];
        long fileBytesRead = 0;

        while (true)
        {
            int bytesRead = source.Read(buffer, 0, buffer.Length);
            if (bytesRead == 0)
                break;

            fileBytesRead = checked(fileBytesRead + bytesRead);
            totalBytesRead = checked(totalBytesRead + bytesRead);
            if (fileBytesRead > limits.MaxEntryBytes)
                throw new GamePackageException($"File '{path}' exceeds the configured entry size limit.");
            if (totalBytesRead > limits.MaxTotalUncompressedBytes)
                throw new GamePackageException("The package exceeds the configured total uncompressed size limit.");

            hash.AppendData(buffer, 0, bytesRead);
            destination.Write(buffer, 0, bytesRead);
        }

        return fileBytesRead;
    }

    private static GamePackageManifest CopyMetadata(
        GamePackageManifest source,
        List<GamePackageFile> files)
    {
        return new GamePackageManifest
        {
            FormatVersion = source.FormatVersion,
            Game = new GamePackageGame
            {
                Id = source.Game.Id,
                Title = source.Game.Title,
                Version = source.Game.Version
            },
            RuntimeApi = new GamePackageRuntimeApi
            {
                Minimum = source.RuntimeApi.Minimum,
                MaximumExclusive = source.RuntimeApi.MaximumExclusive
            },
            EntryScene = source.EntryScene,
            ScriptRuntime = source.ScriptRuntime is null
                ? null
                : new GamePackageScriptRuntime
                {
                    Id = source.ScriptRuntime.Id,
                    ApiVersion = source.ScriptRuntime.ApiVersion
                },
            RequiredCapabilities = source.RequiredCapabilities
                .OrderBy(capability => capability, StringComparer.Ordinal)
                .ToList(),
            Files = files.OrderBy(file => file.Path, StringComparer.Ordinal).ToList()
        };
    }

    private sealed class BoundedWriteStream : Stream
    {
        private readonly Stream _inner;
        private readonly long _limit;

        public BoundedWriteStream(Stream inner, long limit)
        {
            _inner = inner;
            _limit = limit;
        }

        public override bool CanRead => false;
        public override bool CanSeek => _inner.CanSeek;
        public override bool CanWrite => true;
        public override long Length => _inner.Length;
        public override long Position
        {
            get => _inner.Position;
            set
            {
                if (value < 0 || value > _limit)
                    throw new GamePackageException("The generated archive exceeds the configured size limit.");
                _inner.Position = value;
            }
        }

        public override void Flush() => _inner.Flush();

        public override long Seek(long offset, SeekOrigin origin)
        {
            long position = _inner.Seek(offset, origin);
            if (position < 0 || position > _limit)
                throw new GamePackageException("The generated archive exceeds the configured size limit.");
            return position;
        }

        public override void SetLength(long value)
        {
            if (value < 0 || value > _limit)
                throw new GamePackageException("The generated archive exceeds the configured size limit.");
            _inner.SetLength(value);
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            EnsureWriteFits(count);
            _inner.Write(buffer, offset, count);
        }

        public override void Write(ReadOnlySpan<byte> buffer)
        {
            EnsureWriteFits(buffer.Length);
            _inner.Write(buffer);
        }

        public override void WriteByte(byte value)
        {
            EnsureWriteFits(1);
            _inner.WriteByte(value);
        }

        public override int Read(byte[] buffer, int offset, int count) =>
            throw new NotSupportedException();

        private void EnsureWriteFits(int count)
        {
            long endPosition = checked(_inner.Position + count);
            if (Math.Max(_inner.Length, endPosition) > _limit)
                throw new GamePackageException("The generated archive exceeds the configured size limit.");
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
        }
    }
}
