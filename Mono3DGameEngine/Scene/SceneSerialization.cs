using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Xna.Framework;
using Mono3DGameEngine.Graphics;
using Mono3DGameEngine.Physics;

namespace Mono3DGameEngine.Scene;

public sealed class Prefab
{
    private readonly string _json;

    public string Name { get; }

    private Prefab(string name, string json)
    {
        Name = name;
        _json = json;
    }

    public static Prefab FromGameObject(GameObject root)
    {
        ArgumentNullException.ThrowIfNull(root);
        if (root.IsDestroyed)
            throw new InvalidOperationException("A destroyed GameObject cannot be converted into a prefab.");

        string name = string.IsNullOrWhiteSpace(root.Name) ? "Prefab" : root.Name;
        JsonObject data = SceneSerializer.SerializeObjectTree(root, includeName: true);
        return new Prefab(name, data.ToJsonString(SceneSerializer.JsonOptions));
    }

    public string ToJson() => _json;

    public static Prefab FromJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            throw new ArgumentException("Prefab JSON cannot be empty.", nameof(json));

        JsonNode node = SceneSerializer.ParseAndValidate(json);
        JsonObject root = node.AsObject();
        string name = root["name"]?.GetValue<string>() ?? "Prefab";
        return new Prefab(name, json);
    }

    public GameObject Instantiate(Scene scene = null)
    {
        JsonNode node = SceneSerializer.ParseAndValidate(_json);
        Dictionary<string, GameObject> objects = SceneSerializer.DeserializeObjectTree(node.AsObject());
        GameObject root = objects.Count == 0 ? null : objects[node.AsObject()["name"]!.GetValue<string>()];
        if (root == null)
            throw new InvalidOperationException("Prefab JSON does not contain a valid root object.");
        if (scene != null)
        {
            SceneSerializer.AttachObjectTree(scene, root);
        }
        return root;
    }
}

public sealed class SerializedScene : Scene
{
}

public static class SceneSerializer
{
    internal static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public const int MaxObjects = 10_000;

    public static string Serialize(Scene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        if (string.IsNullOrWhiteSpace(scene.Name))
            throw new InvalidOperationException("Scene name cannot be empty.");
        if (scene.GameObjects.Count > MaxObjects)
            throw new InvalidOperationException($"A scene cannot contain more than {MaxObjects} objects.");

        var root = new JsonObject
        {
            ["name"] = scene.Name,
            ["objects"] = new JsonArray()
        };
        var objects = root["objects"]!.AsArray();

        foreach (GameObject gameObject in scene.GameObjects)
        {
            if (gameObject.IsDestroyed)
                continue;
            if (gameObject.Transform.Parent == null)
                objects.Add(SerializeObject(gameObject));
        }

        return root.ToJsonString(JsonOptions);
    }

    public static Scene Deserialize(string json, string sceneName = null)
    {
        JsonNode root = ParseAndValidate(json);
        JsonObject document = root.AsObject();
        string name = sceneName ?? document["name"]?.GetValue<string>();
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Scene JSON must contain a non-empty name.", nameof(json));

        JsonArray objects = document["objects"]?.AsArray()
            ?? throw new ArgumentException("Scene JSON must contain an objects array.", nameof(json));
        if (objects.Count > MaxObjects)
            throw new ArgumentException($"A scene cannot contain more than {MaxObjects} objects.", nameof(json));

        var scene = new SerializedScene { Name = name };
        var lookup = new Dictionary<string, GameObject>(StringComparer.Ordinal);

        foreach (JsonNode node in objects)
            DeserializeObjectNode(scene, node.AsObject(), null, lookup);

        return scene;
    }

    public static Prefab SerializePrefab(GameObject root)
    {
        return Prefab.FromGameObject(root);
    }

    internal static JsonObject SerializeObjectTree(GameObject root, bool includeName)
    {
        return SerializeObject(root);
    }

    private static JsonObject SerializeObject(GameObject gameObject)
    {
        var objectData = new JsonObject
        {
            ["name"] = gameObject.Name,
            ["active"] = gameObject.IsActive,
            ["transform"] = new JsonObject
            {
                ["position"] = ToArray(gameObject.Transform.Position),
                ["rotationEulerDegrees"] = ToArray(ToDegrees(gameObject.Transform.EulerAngles)),
                ["scale"] = ToArray(gameObject.Transform.Scale)
            },
            ["components"] = new JsonArray()
        };

        foreach (Component component in gameObject.GetComponents<Component>())
        {
            JsonObject componentData = SerializeComponent(component);
            if (componentData != null)
                objectData["components"]!.AsArray().Add(componentData);
        }

        JsonArray children = new JsonArray();
        foreach (Transform child in GetChildren(gameObject.Transform))
        {
            if (child.GameObject != null && !child.GameObject.IsDestroyed)
                children.Add(SerializeObject(child.GameObject));
        }
        if (children.Count > 0)
            objectData["children"] = children;

        return objectData;
    }

    private static IEnumerable<Transform> GetChildren(Transform transform)
    {
        var property = typeof(Transform).GetField("_children", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        if (property?.GetValue(transform) is IReadOnlyList<Transform> children)
        {
            foreach (Transform child in children)
                yield return child;
        }
    }

    private static JsonObject SerializeComponent(Component component)
    {
        return component switch
        {
            Camera camera => new JsonObject
            {
                ["type"] = "camera",
                ["enabled"] = camera.IsEnabled,
                ["fieldOfViewDegrees"] = MathHelper.ToDegrees(camera.FieldOfView),
                ["nearPlane"] = camera.NearPlane,
                ["farPlane"] = camera.FarPlane
            },
            PrimitiveRenderer primitive => new JsonObject
            {
                ["type"] = "primitiveRenderer",
                ["enabled"] = primitive.IsEnabled,
                ["primitive"] = primitive.Type.ToString().ToLowerInvariant(),
                ["color"] = $"#{primitive.Color.R:X2}{primitive.Color.G:X2}{primitive.Color.B:X2}",
                ["wireframe"] = primitive.Wireframe
            },
            DirectionalLight light => new JsonObject
            {
                ["type"] = "directionalLight",
                ["enabled"] = light.IsEnabled,
                ["color"] = $"#{light.Color.R:X2}{light.Color.G:X2}{light.Color.B:X2}",
                ["intensity"] = light.Intensity
            },
            PointLight light => new JsonObject
            {
                ["type"] = "pointLight",
                ["enabled"] = light.IsEnabled,
                ["range"] = light.Range,
                ["attenuation"] = light.Attenuation
            },
            BoxCollider collider => new JsonObject
            {
                ["type"] = "boxCollider",
                ["enabled"] = collider.IsEnabled,
                ["size"] = ToArray(collider.Size),
                ["isTrigger"] = collider.IsTrigger,
                ["center"] = ToArray(collider.Center),
                ["layer"] = collider.Layer,
                ["collisionMask"] = collider.CollisionMask
            },
            SphereCollider collider => new JsonObject
            {
                ["type"] = "sphereCollider",
                ["enabled"] = collider.IsEnabled,
                ["radius"] = collider.Radius,
                ["isTrigger"] = collider.IsTrigger,
                ["center"] = ToArray(collider.Center),
                ["layer"] = collider.Layer,
                ["collisionMask"] = collider.CollisionMask
            },
            Rigidbody body => new JsonObject
            {
                ["type"] = "rigidbody",
                ["enabled"] = body.IsEnabled,
                ["mass"] = body.Mass,
                ["drag"] = body.Drag,
                ["angularDrag"] = body.AngularDrag,
                ["restitution"] = body.Restitution,
                ["useGravity"] = body.UseGravity,
                ["isKinematic"] = body.IsKinematic
            },
            _ => null
        };
    }

    private static void DeserializeObjectNode(Scene scene, JsonObject data, Transform parent, Dictionary<string, GameObject> lookup)
    {
        string name = data["name"]?.GetValue<string>()
            ?? throw new ArgumentException("Serialized game object is missing name.");
        if (lookup.ContainsKey(name))
            throw new ArgumentException($"Serialized scene contains duplicate object name '{name}'.");

        var gameObject = new GameObject(name);
        if (data["active"] is JsonNode active)
            gameObject.IsActive = active.GetValue<bool>();
        if (data["transform"] is JsonObject transform)
        {
            if (transform["position"] is JsonNode position)
                gameObject.Transform.Position = ReadVector(position);
            if (transform["rotationEulerDegrees"] is JsonNode rotation)
                gameObject.Transform.EulerAngles = ToRadians(ReadVector(rotation));
            if (transform["scale"] is JsonNode scale)
                gameObject.Transform.Scale = ReadVector(scale);
        }
        if (parent != null)
            gameObject.Transform.SetParent(parent);

        scene.AddGameObject(gameObject);
        lookup.Add(name, gameObject);

        if (data["components"] is JsonArray components)
        {
            foreach (JsonNode componentNode in components)
                DeserializeComponent(gameObject, componentNode.AsObject());
        }

        if (data["children"] is JsonArray children)
        {
            foreach (JsonNode child in children)
                DeserializeObjectNode(scene, child.AsObject(), gameObject.Transform, lookup);
        }
    }

    private static void DeserializeComponent(GameObject gameObject, JsonObject data)
    {
        string type = data["type"]?.GetValue<string>()
            ?? throw new ArgumentException("Serialized component is missing type.");
        Component component;

        switch (type)
        {
            case "camera":
                var camera = gameObject.AddComponent<Camera>();
                if (data["fieldOfViewDegrees"] is JsonNode fov)
                    camera.FieldOfView = MathHelper.ToRadians(fov.GetValue<float>());
                if (data["nearPlane"] is JsonNode near)
                    camera.NearPlane = near.GetValue<float>();
                if (data["farPlane"] is JsonNode far)
                    camera.FarPlane = far.GetValue<float>();
                component = camera;
                break;
            case "primitiveRenderer":
                var primitive = gameObject.AddComponent<PrimitiveRenderer>();
                if (data["primitive"] is JsonNode primitiveName)
                    primitive.Type = Enum.Parse<PrimitiveRenderer.PrimitiveType>(primitiveName.GetValue<string>(), true);
                if (data["wireframe"] is JsonNode wireframe)
                    primitive.Wireframe = wireframe.GetValue<bool>();
                if (data["color"] is JsonNode colorNode)
                    primitive.Color = ReadColor(colorNode.GetValue<string>());
                component = primitive;
                break;
            case "directionalLight":
                var directional = gameObject.AddComponent<DirectionalLight>();
                ReadLight(data, directional);
                component = directional;
                break;
            case "pointLight":
                var point = gameObject.AddComponent<PointLight>();
                ReadLight(data, point);
                if (data["range"] is JsonNode range)
                    point.Range = range.GetValue<float>();
                if (data["attenuation"] is JsonNode attenuation)
                    point.Attenuation = attenuation.GetValue<float>();
                component = point;
                break;
            case "boxCollider":
                var box = gameObject.AddComponent<BoxCollider>();
                ReadColliderBox(data, box);
                component = box;
                break;
            case "sphereCollider":
                var sphere = gameObject.AddComponent<SphereCollider>();
                ReadColliderSphere(data, sphere);
                component = sphere;
                break;
            case "rigidbody":
                var body = gameObject.AddComponent<Rigidbody>();
                if (data["mass"] is JsonNode mass)
                    body.Mass = mass.GetValue<float>();
                if (data["drag"] is JsonNode drag)
                    body.Drag = drag.GetValue<float>();
                if (data["angularDrag"] is JsonNode angularDrag)
                    body.AngularDrag = angularDrag.GetValue<float>();
                if (data["restitution"] is JsonNode restitution)
                    body.Restitution = restitution.GetValue<float>();
                if (data["useGravity"] is JsonNode useGravity)
                    body.UseGravity = useGravity.GetValue<bool>();
                if (data["isKinematic"] is JsonNode isKinematic)
                    body.IsKinematic = isKinematic.GetValue<bool>();
                component = body;
                break;
            default:
                throw new ArgumentException($"Unsupported serialized component type '{type}'.");
        }

        if (data["enabled"] is JsonNode enabled)
            component.IsEnabled = enabled.GetValue<bool>();
    }

    private static void ReadColliderBox(JsonObject data, BoxCollider collider)
    {
        if (data["size"] is JsonNode size)
            collider.Size = ReadVector(size);
        if (data["isTrigger"] is JsonNode trigger)
            collider.IsTrigger = trigger.GetValue<bool>();
        if (data["center"] is JsonNode center)
            collider.Center = ReadVector(center);
        if (data["layer"] is JsonNode layer)
            collider.Layer = layer.GetValue<int>();
        if (data["collisionMask"] is JsonNode mask)
            collider.CollisionMask = mask.GetValue<uint>();
    }

    private static void ReadColliderSphere(JsonObject data, SphereCollider collider)
    {
        if (data["radius"] is JsonNode radius)
            collider.Radius = radius.GetValue<float>();
        if (data["isTrigger"] is JsonNode trigger)
            collider.IsTrigger = trigger.GetValue<bool>();
        if (data["center"] is JsonNode center)
            collider.Center = ReadVector(center);
        if (data["layer"] is JsonNode layer)
            collider.Layer = layer.GetValue<int>();
        if (data["collisionMask"] is JsonNode mask)
            collider.CollisionMask = mask.GetValue<uint>();
    }

    internal static Dictionary<string, GameObject> DeserializeObjectTree(JsonObject root)
    {
        var scene = new SerializedScene { Name = "Prefab" };
        var lookup = new Dictionary<string, GameObject>(StringComparer.Ordinal);
        DeserializeObjectNode(scene, root, null, lookup);
        return lookup;
    }

    internal static void AttachObjectTree(Scene scene, GameObject root)
    {
        root.Scene = null;
        scene.AddGameObject(root);
        foreach (Transform child in GetChildren(root.Transform))
        {
            child.GameObject.Scene = null;
            AttachObjectTree(scene, child.GameObject);
        }
    }

    internal static JsonNode ParseAndValidate(string json)
    {
        try
        {
            JsonNode node = JsonNode.Parse(json, documentOptions: new JsonDocumentOptions
            {
                AllowTrailingCommas = false,
                CommentHandling = JsonCommentHandling.Disallow,
                MaxDepth = 32
            });
            return node ?? throw new ArgumentException("Serialized data is empty.");
        }
        catch (JsonException exception)
        {
            throw new ArgumentException("Serialized data contains invalid JSON.", exception);
        }
    }

    private static void ReadLight(JsonObject data, Light light)
    {
        if (data["color"] is JsonNode colorNode)
            light.Color = ReadColor(colorNode.GetValue<string>());
        if (data["intensity"] is JsonNode intensity)
            light.Intensity = intensity.GetValue<float>();
    }

    private static Color ReadColor(string value)
    {
        if (value?.Length == 7 && value[0] == '#')
        {
            try
            {
                return new Color(
                    Convert.ToByte(value.Substring(1, 2), 16),
                    Convert.ToByte(value.Substring(3, 2), 16),
                    Convert.ToByte(value.Substring(5, 2), 16));
            }
            catch (FormatException)
            {
            }
        }
        throw new ArgumentException("Serialized color must use #RRGGBB format.");
    }

    private static JsonArray ToArray(Vector3 value) => new JsonArray(value.X, value.Y, value.Z);

    private static Vector3 ReadVector(JsonNode node)
    {
        if (node is not JsonArray array || array.Count != 3)
            throw new ArgumentException("Serialized vector must contain three numbers.");
        float x = array[0]?.GetValue<float>() ?? 0f;
        float y = array[1]?.GetValue<float>() ?? 0f;
        float z = array[2]?.GetValue<float>() ?? 0f;
        if (!float.IsFinite(x) || !float.IsFinite(y) || !float.IsFinite(z))
            throw new ArgumentException("Serialized vector values must be finite.");
        return new Vector3(x, y, z);
    }

    private static Vector3 ToDegrees(Vector3 radians) => new Vector3(
        MathHelper.ToDegrees(radians.X),
        MathHelper.ToDegrees(radians.Y),
        MathHelper.ToDegrees(radians.Z));

    private static Vector3 ToRadians(Vector3 degrees) => new Vector3(
        MathHelper.ToRadians(degrees.X),
        MathHelper.ToRadians(degrees.Y),
        MathHelper.ToRadians(degrees.Z));
}
