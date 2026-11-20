using System.Globalization;
using System.Text.Json;

namespace Mono3DGameEngine.GamePackage;

public static class GamePackageSceneValidator
{
    public const int MaxSceneBytes = 4 * 1024 * 1024;
    public const int MaxGameObjects = 10_000;
    public const int MaxComponentsPerObject = 32;

    public static void Validate(Stream sceneStream, string scenePath)
    {
        ArgumentNullException.ThrowIfNull(sceneStream);
        if (string.IsNullOrEmpty(scenePath))
            throw new ArgumentException("A scene path is required.", nameof(scenePath));

        try
        {
            using JsonDocument document = JsonDocument.Parse(sceneStream, new JsonDocumentOptions { MaxDepth = 32 });
            JsonElement root = document.RootElement;
            ValidateNoDuplicateProperties(root, scenePath);
            ValidateObject(root, "scene", "name", "objects");
            RequireProperties(root, "scene", "name", "objects");
            ReadNonEmptyString(root, "name", "scene");

            JsonElement objects = root.GetProperty("objects");
            if (objects.ValueKind != JsonValueKind.Array || objects.GetArrayLength() > MaxGameObjects)
                throw Invalid(scenePath, $"Scene objects must be an array containing at most {MaxGameObjects} objects.");

            foreach (JsonElement gameObject in objects.EnumerateArray())
                ValidateGameObject(gameObject, scenePath);
        }
        catch (JsonException exception)
        {
            throw new GamePackageException($"Scene '{scenePath}' does not contain valid JSON.", exception, scenePath);
        }
        catch (GamePackageException exception) when (exception.FilePath is null)
        {
            throw new GamePackageException(exception.Message, exception, scenePath);
        }
    }

    private static void ValidateGameObject(JsonElement element, string scenePath)
    {
        ValidateObject(element, "game object", "name", "active", "transform", "components");
        RequireProperties(element, "game object", "name");
        string name = ReadNonEmptyString(element, "name", "game object");
        if (element.TryGetProperty("active", out JsonElement active) && active.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            throw Invalid(scenePath, $"Game object '{name}' active must be a boolean.");

        if (element.TryGetProperty("transform", out JsonElement transform))
        {
            ValidateObject(transform, "transform", "position", "rotationEulerDegrees", "scale");
            foreach (string vectorName in new[] { "position", "rotationEulerDegrees", "scale" })
            {
                if (transform.TryGetProperty(vectorName, out JsonElement vector))
                    ValidateVector3(vector, $"{vectorName} for '{name}'", scenePath);
            }
        }

        if (!element.TryGetProperty("components", out JsonElement components))
            return;
        if (components.ValueKind != JsonValueKind.Array || components.GetArrayLength() > MaxComponentsPerObject)
            throw Invalid(scenePath, $"Game object '{name}' components must be an array containing at most {MaxComponentsPerObject} components.");
        foreach (JsonElement component in components.EnumerateArray())
            ValidateComponent(component, name, scenePath);
    }

    private static void ValidateComponent(JsonElement element, string objectName, string scenePath)
    {
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty("type", out JsonElement typeElement) || typeElement.ValueKind != JsonValueKind.String)
            throw Invalid(scenePath, $"Every component on '{objectName}' must declare a string type.");
        string type = typeElement.GetString()!;
        if (element.TryGetProperty("enabled", out JsonElement enabled) && enabled.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            throw Invalid(scenePath, $"Component '{type}' on '{objectName}' enabled must be a boolean.");

        string[] allowed = type switch
        {
            "camera" => new[] { "type", "enabled", "fieldOfViewDegrees", "nearPlane", "farPlane" },
            "firstPersonCamera" => new[] { "type", "enabled", "moveSpeed", "lookSpeed" },
            "primitiveRenderer" => new[] { "type", "enabled", "primitive", "color", "wireframe" },
            "directionalLight" => new[] { "type", "enabled" },
            _ => throw Invalid(scenePath, $"Component type '{type}' is not supported by scene-json-v1.")
        };
        ValidateObject(element, $"{type} component", allowed);

        if (type == "camera")
        {
            float fov = ReadPositiveNumber(element, "fieldOfViewDegrees", 45f, scenePath);
            float near = ReadPositiveNumber(element, "nearPlane", 0.1f, scenePath);
            float far = ReadPositiveNumber(element, "farPlane", 1000f, scenePath);
            if (fov >= 180f || far <= near)
                throw Invalid(scenePath, $"Camera settings on '{objectName}' are outside valid ranges.");
        }
        else if (type == "firstPersonCamera")
        {
            _ = ReadPositiveNumber(element, "moveSpeed", 1f, scenePath);
            _ = ReadPositiveNumber(element, "lookSpeed", 1f, scenePath);
        }
        else if (type == "primitiveRenderer")
        {
            if (element.TryGetProperty("primitive", out JsonElement primitive) &&
                (primitive.ValueKind != JsonValueKind.String || primitive.GetString() is not ("cube" or "sphere" or "cylinder" or "cone" or "plane")))
                throw Invalid(scenePath, "primitive must be cube, sphere, cylinder, cone, or plane.");
            if (element.TryGetProperty("color", out JsonElement color) && !IsColor(color))
                throw Invalid(scenePath, "primitiveRenderer color must use the #RRGGBB format.");
            if (element.TryGetProperty("wireframe", out JsonElement wireframe) && wireframe.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
                throw Invalid(scenePath, "primitiveRenderer wireframe must be a boolean.");
        }
    }

    private static float ReadPositiveNumber(JsonElement parent, string property, float defaultValue, string scenePath)
    {
        if (!parent.TryGetProperty(property, out JsonElement value))
            return defaultValue;
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetSingle(out float number) || !float.IsFinite(number) || number <= 0f)
            throw Invalid(scenePath, $"{property} must be a finite number greater than zero.");
        return number;
    }

    private static void ValidateVector3(JsonElement element, string description, string scenePath)
    {
        if (element.ValueKind != JsonValueKind.Array || element.GetArrayLength() != 3)
            throw Invalid(scenePath, $"{description} must be a three-number array.");
        foreach (JsonElement value in element.EnumerateArray())
        {
            if (value.ValueKind != JsonValueKind.Number || !value.TryGetSingle(out float number) || !float.IsFinite(number))
                throw Invalid(scenePath, $"{description} must contain finite numbers.");
        }
    }

    private static bool IsColor(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.String)
            return false;
        string value = element.GetString()!;
        return value.Length == 7 && value[0] == '#' &&
            byte.TryParse(value.AsSpan(1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out _) &&
            byte.TryParse(value.AsSpan(3, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out _) &&
            byte.TryParse(value.AsSpan(5, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out _);
    }

    private static string ReadNonEmptyString(JsonElement parent, string property, string description)
    {
        JsonElement element = parent.GetProperty(property);
        if (element.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(element.GetString()))
            throw new GamePackageException($"The {description} '{property}' must be a non-empty string.");
        return element.GetString()!;
    }

    private static void ValidateObject(JsonElement element, string description, params string[] allowedProperties)
    {
        if (element.ValueKind != JsonValueKind.Object)
            throw new GamePackageException($"The {description} must be an object.");
        var allowed = new HashSet<string>(allowedProperties, StringComparer.Ordinal);
        foreach (JsonProperty property in element.EnumerateObject())
        {
            if (!allowed.Contains(property.Name))
                throw new GamePackageException($"The {description} contains unsupported property '{property.Name}'.");
        }
    }

    private static void RequireProperties(JsonElement element, string description, params string[] requiredProperties)
    {
        foreach (string property in requiredProperties)
        {
            if (!element.TryGetProperty(property, out _))
                throw new GamePackageException($"The {description} is missing required property '{property}'.");
        }
    }

    private static void ValidateNoDuplicateProperties(JsonElement element, string scenePath)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (JsonProperty property in element.EnumerateObject())
            {
                if (!names.Add(property.Name))
                    throw Invalid(scenePath, $"Scene JSON contains duplicate property '{property.Name}'.");
                ValidateNoDuplicateProperties(property.Value, scenePath);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement child in element.EnumerateArray())
                ValidateNoDuplicateProperties(child, scenePath);
        }
    }

    private static GamePackageException Invalid(string scenePath, string message) => new($"Scene '{scenePath}': {message}");
}
