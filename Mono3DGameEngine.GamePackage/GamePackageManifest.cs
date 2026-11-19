namespace Mono3DGameEngine.GamePackage;

public sealed class GamePackageManifest
{
    public int FormatVersion { get; set; } = 1;
    public GamePackageGame Game { get; set; } = new();
    public GamePackageRuntimeApi RuntimeApi { get; set; } = new();
    public string EntryScene { get; set; } = string.Empty;
    public GamePackageScriptRuntime? ScriptRuntime { get; set; }
    public List<string> RequiredCapabilities { get; set; } = new();
    public List<GamePackageFile> Files { get; set; } = new();
}

public sealed class GamePackageGame
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
}

public sealed class GamePackageRuntimeApi
{
    public string Minimum { get; set; } = string.Empty;
    public string? MaximumExclusive { get; set; }
}

public sealed class GamePackageScriptRuntime
{
    public string Id { get; set; } = string.Empty;
    public int ApiVersion { get; set; }
}

public sealed class GamePackageFile
{
    public string Path { get; set; } = string.Empty;
    public string Kind { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string Sha256 { get; set; } = string.Empty;
}

public sealed class GamePackageFileSource
{
    public GamePackageFileSource(string path, string kind, Stream content)
    {
        Path = path ?? throw new ArgumentNullException(nameof(path));
        Kind = kind ?? throw new ArgumentNullException(nameof(kind));
        Content = content ?? throw new ArgumentNullException(nameof(content));
    }

    public string Path { get; }
    public string Kind { get; }
    public Stream Content { get; }
}

public static class GamePackageFileKinds
{
    public const string Scene = "scene";
    public const string Script = "script";
    public const string Asset = "asset";
    public const string Content = "content";
    public const string Data = "data";
}
