using System.Text.Json;

namespace Mono3DGameEngine.GamePackage;

internal static class GamePackageJson
{
    public static JsonSerializerOptions Options { get; } = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = false,
        AllowTrailingCommas = false,
        ReadCommentHandling = JsonCommentHandling.Disallow,
        MaxDepth = 32
    };

    public static GamePackageManifest DeserializeManifest(byte[] json)
    {
        using JsonDocument document = JsonDocument.Parse(
            json,
            new JsonDocumentOptions
            {
                AllowTrailingCommas = false,
                CommentHandling = JsonCommentHandling.Disallow,
                MaxDepth = 32
            });

        JsonElement root = document.RootElement;
        ValidateNoDuplicateProperties(root);

        JsonElement game = RequireObject(root, "game");
        RequireProperties(game, "id", "title", "version");

        JsonElement runtimeApi = RequireObject(root, "runtimeApi");
        RequireProperties(runtimeApi, "minimum", "maximumExclusive");

        RequireProperties(
            root,
            "formatVersion",
            "game",
            "runtimeApi",
            "entryScene",
            "requiredCapabilities",
            "files");

        JsonElement files = root.GetProperty("files");
        if (files.ValueKind != JsonValueKind.Array)
            throw new GamePackageException("manifest.files must be an array.");

        foreach (JsonElement file in files.EnumerateArray())
        {
            if (file.ValueKind != JsonValueKind.Object)
                throw new GamePackageException("Every manifest file entry must be an object.");
            RequireProperties(file, "path", "kind", "sizeBytes", "sha256");
        }

        if (root.TryGetProperty("scriptRuntime", out JsonElement scriptRuntime) &&
            scriptRuntime.ValueKind != JsonValueKind.Null)
        {
            if (scriptRuntime.ValueKind != JsonValueKind.Object)
                throw new GamePackageException("manifest.scriptRuntime must be an object or null.");
            RequireProperties(scriptRuntime, "id", "apiVersion");
        }

        return JsonSerializer.Deserialize<GamePackageManifest>(root.GetRawText(), Options) ??
            throw new GamePackageException("The package manifest is empty or null.");
    }

    private static JsonElement RequireObject(JsonElement parent, string propertyName)
    {
        if (parent.ValueKind != JsonValueKind.Object ||
            !parent.TryGetProperty(propertyName, out JsonElement value) ||
            value.ValueKind != JsonValueKind.Object)
        {
            throw new GamePackageException($"manifest.{propertyName} must be an object.");
        }

        return value;
    }

    private static void RequireProperties(JsonElement element, params string[] names)
    {
        foreach (string name in names)
        {
            if (!element.TryGetProperty(name, out _))
                throw new GamePackageException($"The manifest is missing required property '{name}'.");
        }
    }

    private static void ValidateNoDuplicateProperties(JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (JsonProperty property in element.EnumerateObject())
                {
                    if (!names.Add(property.Name))
                        throw new GamePackageException($"The manifest contains duplicate property '{property.Name}'.");
                    ValidateNoDuplicateProperties(property.Value);
                }
                break;

            case JsonValueKind.Array:
                foreach (JsonElement child in element.EnumerateArray())
                    ValidateNoDuplicateProperties(child);
                break;
        }
    }
}
