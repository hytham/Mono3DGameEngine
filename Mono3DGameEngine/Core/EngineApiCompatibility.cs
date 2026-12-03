using System;
using System.Collections.Generic;

namespace Mono3DGameEngine.Core;

public readonly record struct EngineApiVersion(int Major, int Minor, int Patch)
{
    public static EngineApiVersion Parse(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Engine API version cannot be empty.", nameof(value));
        string[] parts = value.Split('.');
        if (parts.Length != 3 ||
            !int.TryParse(parts[0], out int major) ||
            !int.TryParse(parts[1], out int minor) ||
            !int.TryParse(parts[2], out int patch) ||
            major < 0 || minor < 0 || patch < 0)
            throw new ArgumentException("Engine API version must use Major.Minor.Patch format.", nameof(value));
        return new EngineApiVersion(major, minor, patch);
    }

    public bool IsCompatibleWith(EngineApiVersion consumerMinimum, EngineApiVersion consumerMaximumExclusive)
    {
        if (CompareTo(consumerMinimum) < 0)
            return false;
        if (CompareTo(consumerMaximumExclusive) >= 0)
            return false;
        return true;
    }

    public int CompareTo(EngineApiVersion other)
    {
        int major = Major.CompareTo(other.Major);
        if (major != 0)
            return major;
        int minor = Minor.CompareTo(other.Minor);
        if (minor != 0)
            return minor;
        return Patch.CompareTo(other.Patch);
    }

    public override string ToString() => $"{Major}.{Minor}.{Patch}";
}

public sealed class EngineApiRegistry
{
    private readonly object _gate = new();
    private readonly Dictionary<string, EngineApiVersion> _deprecatedApis = new(StringComparer.Ordinal);

    public EngineApiVersion CurrentVersion { get; }

    public EngineApiRegistry(string currentVersion)
    {
        CurrentVersion = EngineApiVersion.Parse(currentVersion);
    }

    public void MarkDeprecated(string apiName, string replacement = null)
    {
        if (string.IsNullOrWhiteSpace(apiName))
            throw new ArgumentException("API name cannot be empty.", nameof(apiName));
        lock (_gate)
            _deprecatedApis[apiName] = CurrentVersion;
    }

    public bool IsDeprecated(string apiName)
    {
        if (string.IsNullOrWhiteSpace(apiName))
            throw new ArgumentException("API name cannot be empty.", nameof(apiName));
        lock (_gate)
            return _deprecatedApis.ContainsKey(apiName);
    }

    public bool IsCompatible(string consumerMinimum, string consumerMaximumExclusive)
    {
        EngineApiVersion minimum = EngineApiVersion.Parse(consumerMinimum);
        EngineApiVersion maximum = EngineApiVersion.Parse(consumerMaximumExclusive);
        if (maximum.CompareTo(minimum) <= 0)
            throw new ArgumentException("Maximum API version must be greater than the minimum.");
        return CurrentVersion.IsCompatibleWith(minimum, maximum);
    }
}
