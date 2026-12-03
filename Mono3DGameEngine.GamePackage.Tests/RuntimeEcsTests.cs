using Mono3DGameEngine.ECS;
using Xunit;

namespace Mono3DGameEngine.GamePackage.Tests;

public class RuntimeEcsTests
{
    private sealed class Position
    {
        public float X { get; set; }
    }

    [Fact]
    public void EntityWorldCreatesQueriesAndDestroysWithGenerations()
    {
        using var world = new EntityWorld();
        EntityId first = world.CreateEntity();
        EntityId second = world.CreateEntity();

        world.AddComponent(first, new Position { X = 10f });
        world.AddComponent(second, new Position { X = 20f });

        Assert.Equal(2, world.EntityCount);
        Assert.Equal(2, world.Query<Position>().Count);
        Assert.Equal(10f, world.GetComponent<Position>(first)?.X);

        world.DestroyEntity(first);
        Assert.Equal(1, world.EntityCount);
        Assert.Null(world.GetComponent<Position>(first));

        EntityId replacement = world.CreateEntity();
        Assert.NotEqual(first, replacement);
        Assert.Null(world.GetComponent<Position>(replacement));
    }

    [Fact]
    public void EntityWorldRejectsInvalidOperationsAndSupportsRemoval()
    {
        using var world = new EntityWorld();
        EntityId entity = world.CreateEntity();

        Assert.False(world.RemoveComponent<Position>(entity));
        world.AddComponent(entity, new Position { X = 3f });
        Assert.True(world.RemoveComponent<Position>(entity));
        Assert.False(world.RemoveComponent<Position>(entity));

        world.DestroyEntity(entity);
        Assert.Throws<InvalidOperationException>(() => world.DestroyEntity(entity));
        Assert.Throws<InvalidOperationException>(() => world.AddComponent(entity, new Position()));

        world.Dispose();
        Assert.Throws<ObjectDisposedException>(() => world.CreateEntity());
    }

    [Fact]
    public void EntityWorldQueryIsStableByEntityIndex()
    {
        using var world = new EntityWorld();
        EntityId third = world.CreateEntity();
        EntityId first = world.CreateEntity();
        EntityId second = world.CreateEntity();

        world.AddComponent(third, new Position { X = 30f });
        world.AddComponent(first, new Position { X = 10f });
        world.AddComponent(second, new Position { X = 20f });

        IReadOnlyList<(EntityId Entity, Position Component)> result = world.Query<Position>();
        Assert.Equal(new[] { 30f, 10f, 20f }, result.Select(item => item.Component.X).ToArray());
    }
}
