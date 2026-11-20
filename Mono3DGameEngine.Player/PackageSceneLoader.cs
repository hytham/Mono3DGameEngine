using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Mono3DGameEngine.GamePackage;
using Mono3DGameEngine.Graphics;
using Mono3DGameEngine.Scene;
using RuntimeScene = Mono3DGameEngine.Scene.Scene;

internal sealed record LoadedPackageScene(string Name, RuntimeScene Scene);

internal static class PackageSceneLoader
{
    private const int MaxSceneBytes = 4 * 1024 * 1024;
    private const int MaxGameObjects = 10_000;
    private const int MaxComponentsPerObject = 32;

    public static LoadedPackageScene Load(GamePackageReader package)
    {
        GamePackageFile file = package.Manifest.Files.Single(
            item => string.Equals(item.Path, package.Manifest.EntryScene, StringComparison.Ordinal));
        if (file.SizeBytes > MaxSceneBytes)
            throw new GamePackageException($"The entry scene exceeds the {MaxSceneBytes}-byte limit.");

        using Stream stream = package.OpenRead(file.Path);
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        byte[] sceneBytes = buffer.ToArray();
        using (var validationStream = new MemoryStream(sceneBytes, writable: false))
            GamePackageSceneValidator.Validate(validationStream, file.Path);

        using JsonDocument document = JsonDocument.Parse(sceneBytes, new JsonDocumentOptions { MaxDepth = 32 });
        return LoadDocument(document);
    }

    private static LoadedPackageScene LoadDocument(JsonDocument document)
    {
        JsonElement root = document.RootElement;
        ValidateNoDuplicateProperties(root);
        ValidateObject(root, "scene", "name", "objects");
        RequireProperties(root, "name", "objects");

        string sceneName = ReadNonEmptyString(root, "name");
        JsonElement objectElements = root.GetProperty("objects");
        if (objectElements.ValueKind != JsonValueKind.Array ||
            objectElements.GetArrayLength() > MaxGameObjects)
        {
            throw Invalid($"Scene objects must be an array containing at most {MaxGameObjects} objects.");
        }

        RuntimeScene scene = new PackageScene();
        Camera.Main = null;
        bool loaded = false;
        try
        {
            foreach (JsonElement objectElement in objectElements.EnumerateArray())
                AddGameObject(scene, objectElement);

            loaded = true;
            return new LoadedPackageScene(sceneName, scene);
        }
        finally
        {
            if (!loaded)
            {
                foreach (GameObject gameObject in scene.GameObjects.ToArray())
                    gameObject.Destroy();
                Camera.Main = null;
            }
        }
    }

    private static void AddGameObject(RuntimeScene scene, JsonElement element)
    {
        ValidateObject(element, "game object", "name", "active", "transform", "components");
        RequireProperties(element, "name");
        string name = ReadNonEmptyString(element, "name");
        var gameObject = new GameObject(name);

        if (element.TryGetProperty("active", out JsonElement active))
        {
            if (active.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
                throw Invalid($"Game object '{name}' active must be a boolean.");
            gameObject.IsActive = active.GetBoolean();
        }

        if (element.TryGetProperty("transform", out JsonElement transform))
            ReadTransform(gameObject.Transform, transform, name);

        scene.AddGameObject(gameObject);
        if (!element.TryGetProperty("components", out JsonElement components))
            return;
        if (components.ValueKind != JsonValueKind.Array ||
            components.GetArrayLength() > MaxComponentsPerObject)
        {
            throw Invalid(
                $"Game object '{name}' components must be an array containing at most {MaxComponentsPerObject} components.");
        }

        foreach (JsonElement component in components.EnumerateArray())
            AddComponent(gameObject, component);
    }

    private static void ReadTransform(Transform transform, JsonElement element, string objectName)
    {
        ValidateObject(element, $"transform for '{objectName}'", "position", "rotationEulerDegrees", "scale");

        if (element.TryGetProperty("position", out JsonElement position))
            transform.Position = ReadVector3(position, $"position for '{objectName}'");
        if (element.TryGetProperty("rotationEulerDegrees", out JsonElement rotation))
        {
            Vector3 degrees = ReadVector3(rotation, $"rotationEulerDegrees for '{objectName}'");
            transform.EulerAngles = new Vector3(
                MathHelper.ToRadians(degrees.X),
                MathHelper.ToRadians(degrees.Y),
                MathHelper.ToRadians(degrees.Z));
        }
        if (element.TryGetProperty("scale", out JsonElement scale))
            transform.Scale = ReadVector3(scale, $"scale for '{objectName}'");
    }

    private static void AddComponent(GameObject gameObject, JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object ||
            !element.TryGetProperty("type", out JsonElement typeElement) ||
            typeElement.ValueKind != JsonValueKind.String)
        {
            throw Invalid($"Every component on '{gameObject.Name}' must declare a string type.");
        }

        string type = typeElement.GetString()!;
        bool enabled = true;
        if (element.TryGetProperty("enabled", out JsonElement enabledElement))
        {
            if (enabledElement.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
                throw Invalid($"Component '{type}' on '{gameObject.Name}' enabled must be a boolean.");
            enabled = enabledElement.GetBoolean();
        }

        Component component;
        switch (type)
        {
            case "camera":
                ValidateObject(
                    element,
                    "camera component",
                    "type",
                    "enabled",
                    "fieldOfViewDegrees",
                    "nearPlane",
                    "farPlane");
                component = gameObject.AddComponent<Camera>();
                ReadCamera((Camera)component, element, gameObject.Name);
                break;

            case "firstPersonCamera":
                ValidateObject(element, "first-person camera component", "type", "enabled", "moveSpeed", "lookSpeed");
                var firstPersonCamera = gameObject.AddComponent<FirstPersonCamera>();
                if (element.TryGetProperty("moveSpeed", out JsonElement moveSpeed))
                    firstPersonCamera.MoveSpeed = ReadPositiveSingle(moveSpeed, "moveSpeed");
                if (element.TryGetProperty("lookSpeed", out JsonElement lookSpeed))
                    firstPersonCamera.LookSpeed = ReadPositiveSingle(lookSpeed, "lookSpeed");
                component = firstPersonCamera;
                break;

            case "primitiveRenderer":
                ValidateObject(element, "primitive renderer component", "type", "enabled", "primitive", "color", "wireframe");
                var primitiveRenderer = gameObject.AddComponent<PrimitiveRenderer>();
                ReadPrimitiveRenderer(primitiveRenderer, element);
                component = primitiveRenderer;
                break;

            case "directionalLight":
                ValidateObject(element, "directional light component", "type", "enabled");
                component = gameObject.AddComponent<DirectionalLight>();
                break;

            default:
                throw Invalid($"Component type '{type}' is not supported by scene-json-v1.");
        }

        component.IsEnabled = enabled;
    }

    private static void ReadCamera(Camera camera, JsonElement element, string objectName)
    {
        float fieldOfView = element.TryGetProperty("fieldOfViewDegrees", out JsonElement fov)
            ? ReadPositiveSingle(fov, "fieldOfViewDegrees")
            : 45f;
        float nearPlane = element.TryGetProperty("nearPlane", out JsonElement near)
            ? ReadPositiveSingle(near, "nearPlane")
            : 0.1f;
        float farPlane = element.TryGetProperty("farPlane", out JsonElement far)
            ? ReadPositiveSingle(far, "farPlane")
            : 1000f;

        if (fieldOfView >= 180f || farPlane <= nearPlane)
            throw Invalid($"Camera settings on '{objectName}' are outside valid ranges.");

        camera.FieldOfView = MathHelper.ToRadians(fieldOfView);
        camera.NearPlane = nearPlane;
        camera.FarPlane = farPlane;
    }

    private static void ReadPrimitiveRenderer(PrimitiveRenderer renderer, JsonElement element)
    {
        if (element.TryGetProperty("primitive", out JsonElement primitive))
        {
            if (primitive.ValueKind != JsonValueKind.String ||
                !TryParsePrimitive(primitive.GetString()!, out PrimitiveRenderer.PrimitiveType primitiveType))
            {
                throw Invalid("primitive must be cube, sphere, cylinder, cone, or plane.");
            }
            renderer.Type = primitiveType;
        }

        if (element.TryGetProperty("color", out JsonElement color))
            renderer.Color = ReadColor(color);
        if (element.TryGetProperty("wireframe", out JsonElement wireframe))
        {
            if (wireframe.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
                throw Invalid("primitiveRenderer wireframe must be a boolean.");
            renderer.Wireframe = wireframe.GetBoolean();
        }
    }

    private static Vector3 ReadVector3(JsonElement element, string description)
    {
        if (element.ValueKind != JsonValueKind.Array || element.GetArrayLength() != 3)
            throw Invalid($"{description} must be a three-number array.");

        float x = ReadFiniteSingle(element[0], description);
        float y = ReadFiniteSingle(element[1], description);
        float z = ReadFiniteSingle(element[2], description);
        return new Vector3(x, y, z);
    }

    private static float ReadPositiveSingle(JsonElement element, string propertyName)
    {
        float value = ReadFiniteSingle(element, propertyName);
        if (value <= 0f)
            throw Invalid($"{propertyName} must be greater than zero.");
        return value;
    }

    private static float ReadFiniteSingle(JsonElement element, string description)
    {
        if (element.ValueKind != JsonValueKind.Number ||
            !element.TryGetSingle(out float value) ||
            !float.IsFinite(value))
        {
            throw Invalid($"{description} must be a finite number.");
        }

        return value;
    }

    private static Color ReadColor(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.String)
            throw Invalid("primitiveRenderer color must use the #RRGGBB format.");

        string value = element.GetString()!;
        if (value.Length != 7 ||
            value[0] != '#' ||
            !byte.TryParse(value.AsSpan(1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte red) ||
            !byte.TryParse(value.AsSpan(3, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte green) ||
            !byte.TryParse(value.AsSpan(5, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte blue))
        {
            throw Invalid("primitiveRenderer color must use the #RRGGBB format.");
        }

        return new Color(red, green, blue);
    }

    private static bool TryParsePrimitive(string value, out PrimitiveRenderer.PrimitiveType primitive)
    {
        switch (value)
        {
            case "cube":
                primitive = PrimitiveRenderer.PrimitiveType.Cube;
                return true;
            case "sphere":
                primitive = PrimitiveRenderer.PrimitiveType.Sphere;
                return true;
            case "cylinder":
                primitive = PrimitiveRenderer.PrimitiveType.Cylinder;
                return true;
            case "cone":
                primitive = PrimitiveRenderer.PrimitiveType.Cone;
                return true;
            case "plane":
                primitive = PrimitiveRenderer.PrimitiveType.Plane;
                return true;
            default:
                primitive = default;
                return false;
        }
    }

    private static string ReadNonEmptyString(JsonElement parent, string propertyName)
    {
        JsonElement element = parent.GetProperty(propertyName);
        if (element.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(element.GetString()))
        {
            throw Invalid($"'{propertyName}' must be a non-empty string.");
        }

        return element.GetString()!;
    }

    private static void ValidateObject(JsonElement element, string description, params string[] allowedProperties)
    {
        if (element.ValueKind != JsonValueKind.Object)
            throw Invalid($"The {description} must be an object.");

        var allowed = new HashSet<string>(allowedProperties, StringComparer.Ordinal);
        foreach (JsonProperty property in element.EnumerateObject())
        {
            if (!allowed.Contains(property.Name))
                throw Invalid($"The {description} contains unsupported property '{property.Name}'.");
        }
    }

    private static void RequireProperties(JsonElement element, params string[] requiredProperties)
    {
        foreach (string property in requiredProperties)
        {
            if (!element.TryGetProperty(property, out _))
                throw Invalid($"The scene is missing required property '{property}'.");
        }
    }

    private static void ValidateNoDuplicateProperties(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (JsonProperty property in element.EnumerateObject())
            {
                if (!names.Add(property.Name))
                    throw Invalid($"Scene JSON contains duplicate property '{property.Name}'.");
                ValidateNoDuplicateProperties(property.Value);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement child in element.EnumerateArray())
                ValidateNoDuplicateProperties(child);
        }
    }

    private static GamePackageException Invalid(string message) => new(message);

    private sealed class PackageScene : RuntimeScene
    {
    }
}
