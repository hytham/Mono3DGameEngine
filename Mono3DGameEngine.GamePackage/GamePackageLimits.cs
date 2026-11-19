namespace Mono3DGameEngine.GamePackage;

public sealed class GamePackageLimits
{
    public static GamePackageLimits Default { get; } = new(
        maxArchiveBytes: 1024L * 1024 * 1024,
        maxManifestBytes: 4L * 1024 * 1024,
        maxEntries: 100_000,
        maxEntryBytes: 512L * 1024 * 1024,
        maxTotalUncompressedBytes: 4L * 1024 * 1024 * 1024);

    public GamePackageLimits(
        long maxArchiveBytes,
        long maxManifestBytes,
        int maxEntries,
        long maxEntryBytes,
        long maxTotalUncompressedBytes)
    {
        if (maxArchiveBytes <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxArchiveBytes));
        if (maxManifestBytes <= 0 || maxManifestBytes > maxArchiveBytes || maxManifestBytes > int.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(maxManifestBytes));
        if (maxEntries <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxEntries));
        if (maxEntryBytes <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxEntryBytes));
        if (maxTotalUncompressedBytes <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxTotalUncompressedBytes));

        MaxArchiveBytes = maxArchiveBytes;
        MaxManifestBytes = maxManifestBytes;
        MaxEntries = maxEntries;
        MaxEntryBytes = maxEntryBytes;
        MaxTotalUncompressedBytes = maxTotalUncompressedBytes;
    }

    public long MaxArchiveBytes { get; }
    public long MaxManifestBytes { get; }
    public int MaxEntries { get; }
    public long MaxEntryBytes { get; }
    public long MaxTotalUncompressedBytes { get; }
}
