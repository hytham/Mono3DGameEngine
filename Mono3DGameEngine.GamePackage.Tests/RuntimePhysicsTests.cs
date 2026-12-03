using Microsoft.Xna.Framework;
using Mono3DGameEngine.Physics;
using Mono3DGameEngine.Scene;
using Xunit;

namespace Mono3DGameEngine.GamePackage.Tests;

public class RuntimePhysicsTests
{
    [Fact]
    public void ColliderMasksRequireBothSidesAndFilterOverlaps()
    {
        var firstObject = new GameObject("first");
        var first = firstObject.AddComponent<SphereCollider>();
        first.Layer = 1;
        first.CollisionMask = 1u << 2;

        var secondObject = new GameObject("second");
        secondObject.Transform.Position = new Vector3(0.75f, 0f, 0f);
        var second = secondObject.AddComponent<SphereCollider>();
        second.Layer = 2;

        var world = new PhysicsWorld();
        world.RegisterCollider(first);
        world.RegisterCollider(second);

        world.CheckCollisions();
        Assert.Contains(first, world.OverlapSphere(new BoundingSphere(Vector3.Zero, 2f), 1u << 1));
        Assert.DoesNotContain(second, world.OverlapSphere(new BoundingSphere(Vector3.Zero, 2f), 1u << 1));

        first.CollisionMask = 1u << 2;
        second.CollisionMask = 1u << 1;
        world.CheckCollisions();
        Assert.Contains(first, world.OverlapSphere(new BoundingSphere(Vector3.Zero, 2f), 1u << 1));
        Assert.Contains(second, world.OverlapSphere(new BoundingSphere(Vector3.Zero, 2f), 1u << 2));
    }

    [Fact]
    public void LayerFilteredSphereAndBoxSweepsReturnClosestHit()
    {
        var nearObject = new GameObject("near");
        nearObject.Transform.Position = new Vector3(2f, 0f, 0f);
        var near = nearObject.AddComponent<SphereCollider>();
        near.Layer = 1;

        var farObject = new GameObject("far");
        farObject.Transform.Position = new Vector3(5f, 0f, 0f);
        var far = farObject.AddComponent<BoxCollider>();
        far.Size = new Vector3(1f);
        far.Layer = 2;

        var world = new PhysicsWorld();
        world.RegisterCollider(near);
        world.RegisterCollider(far);

        Assert.True(world.SphereCast(Vector3.Zero, 0.25f, Vector3.Right, out RaycastHit hit, 10f, 1u << 2));
        Assert.Same(far, hit.Collider);

        var castBox = new BoundingBox(new Vector3(-0.25f), new Vector3(0.25f));
        Assert.True(world.BoxCast(castBox, Vector3.Right, out hit, 10f, 1u << 1));
        Assert.Same(near, hit.Collider);
    }

    [Fact]
    public void InvalidOverlapAndSweepInputsAreRejected()
    {
        var world = new PhysicsWorld();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            world.OverlapSphere(new BoundingSphere(Vector3.Zero, -1f)));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            world.OverlapBox(new BoundingBox(Vector3.One, Vector3.Zero)));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            world.SphereCast(Vector3.Zero, -1f, Vector3.Right, out _));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            world.BoxCast(new BoundingBox(Vector3.One, Vector3.Zero), Vector3.Right, out _));
    }
}
