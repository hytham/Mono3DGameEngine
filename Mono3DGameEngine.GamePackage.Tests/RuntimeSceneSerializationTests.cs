using Microsoft.Xna.Framework;
using Mono3DGameEngine.Graphics;
using Mono3DGameEngine.Physics;
using Mono3DGameEngine.Scene;
using Xunit;

namespace Mono3DGameEngine.GamePackage.Tests;

public class RuntimeSceneSerializationTests
{
    [Fact]
    public void SceneJsonRoundTripsObjectsTransformsHierarchyAndComponents()
    {
        var source = new TestScene { Name = "Serialized" };
        var parent = new GameObject("Parent")
        {
            IsActive = true
        };
        parent.Transform.Position = new Vector3(1f, 2f, 3f);
        parent.Transform.EulerAngles = new Vector3(0.1f, 0.2f, 0.3f);
        parent.Transform.Scale = new Vector3(2f, 3f, 4f);

        var primitive = parent.AddComponent<PrimitiveRenderer>();
        primitive.Type = PrimitiveRenderer.PrimitiveType.Cylinder;
        primitive.Color = new Color(12, 34, 56);
        primitive.Wireframe = true;

        var child = new GameObject("Child");
        child.Transform.Position = new Vector3(4f, 5f, 6f);
        child.Transform.SetParent(parent.Transform);
        var collider = child.AddComponent<BoxCollider>();
        collider.Size = new Vector3(2f, 3f, 4f);
        collider.Layer = 5;
        collider.CollisionMask = (1u << 5) | (1u << 9);

        source.AddGameObject(parent);
        source.AddGameObject(child);

        string json = SceneSerializer.Serialize(source);
        Mono3DGameEngine.Scene.Scene restored = SceneSerializer.Deserialize(json);

        Assert.Equal("Serialized", restored.Name);
        Assert.Equal(2, restored.GameObjects.Count);
        GameObject restoredParent = restored.FindGameObjectWithTag("unused") ?? restored.GameObjects[0];
        Assert.Equal("Parent", restoredParent.Name);
        Assert.Equal(new Vector3(1f, 2f, 3f), restoredParent.Transform.Position);
        Assert.Equal(new Vector3(2f, 3f, 4f), restoredParent.Transform.Scale);

        PrimitiveRenderer restoredPrimitive = restoredParent.GetComponent<PrimitiveRenderer>();
        Assert.NotNull(restoredPrimitive);
        Assert.Equal(PrimitiveRenderer.PrimitiveType.Cylinder, restoredPrimitive.Type);
        Assert.True(restoredPrimitive.Wireframe);

        GameObject restoredChild = restored.GameObjects[1];
        Assert.Equal("Child", restoredChild.Name);
        Assert.Same(restoredParent.Transform, restoredChild.Transform.Parent);
        BoxCollider restoredCollider = restoredChild.GetComponent<BoxCollider>();
        Assert.NotNull(restoredCollider);
        Assert.Equal(5, restoredCollider.Layer);
        Assert.Equal((1u << 5) | (1u << 9), restoredCollider.CollisionMask);
    }

    [Fact]
    public void PrefabCanBeInstantiatedIntoAnotherScene()
    {
        var original = new GameObject("Enemy");
        original.Transform.Position = new Vector3(10f, 0f, -4f);
        original.AddComponent<SphereCollider>().Radius = 1.5f;

        Prefab prefab = SceneSerializer.SerializePrefab(original);
        var target = new TestScene { Name = "Target" };
        GameObject instance = prefab.Instantiate(target);

        Assert.Same(target, instance.Scene);
        Assert.Equal("Enemy", instance.Name);
        Assert.Equal(new Vector3(10f, 0f, -4f), instance.Transform.Position);
        Assert.Equal(1.5f, instance.GetComponent<SphereCollider>()?.Radius);

        Assert.Equal("Enemy", Prefab.FromJson(prefab.ToJson()).Name);
    }

    [Fact]
    public void InvalidSceneAndPrefabJsonIsRejected()
    {
        Assert.Throws<ArgumentException>(() => SceneSerializer.Deserialize("{"));
        Assert.Throws<ArgumentException>(() => Prefab.FromJson("{"));
        Assert.Throws<ArgumentException>(() => SceneSerializer.Deserialize("{\"objects\":[],\"name\":\"\"}"));
    }

    private sealed class TestScene : Mono3DGameEngine.Scene.Scene
    {
    }
}
