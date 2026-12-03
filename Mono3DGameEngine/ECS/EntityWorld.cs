using System;
using System.Collections.Generic;
using System.Linq;

namespace Mono3DGameEngine.ECS;

public readonly struct EntityId : IEquatable<EntityId>
{
    public uint Index { get; }
    public uint Generation { get; }

    internal EntityId(uint index, uint generation)
    {
        Index = index;
        Generation = generation;
    }

    public bool Equals(EntityId other) => Index == other.Index && Generation == other.Generation;
    public override bool Equals(object obj) => obj is EntityId other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(Index, Generation);
    public override string ToString() => $"{Index}.{Generation}";
}

public sealed class EntityWorld : IDisposable
{
    private readonly object _gate = new();
    private readonly List<uint> _generations = new();
    private readonly Stack<uint> _freeIndices = new();
    private readonly Dictionary<Type, Dictionary<uint, object>> _components = new();
    private readonly HashSet<uint> _alive = new();
    private bool _disposed;

    public int EntityCount
    {
        get
        {
            lock (_gate)
                return _alive.Count;
        }
    }

    public EntityId CreateEntity()
    {
        lock (_gate)
        {
            ThrowIfDisposed();
            uint index;
            uint generation;
            if (_freeIndices.Count > 0)
            {
                index = _freeIndices.Pop();
                generation = _generations[(int)index];
            }
            else
            {
                index = (uint)_generations.Count;
                generation = 1;
                _generations.Add(generation);
            }

            _alive.Add(index);
            return new EntityId(index, generation);
        }
    }

    public void DestroyEntity(EntityId entity)
    {
        lock (_gate)
        {
            ThrowIfDisposed();
            if (!IsAliveLocked(entity))
                throw new InvalidOperationException($"Entity {entity} is not alive.");

            foreach (Dictionary<uint, object> componentSet in _components.Values)
                componentSet.Remove(entity.Index);

            _alive.Remove(entity.Index);
            _generations[(int)entity.Index]++;
            _freeIndices.Push(entity.Index);
        }
    }

    public T AddComponent<T>(EntityId entity, T component) where T : class
    {
        ArgumentNullException.ThrowIfNull(component);
        lock (_gate)
        {
            ThrowIfDisposed();
            if (!IsAliveLocked(entity))
                throw new InvalidOperationException($"Entity {entity} is not alive.");

            Type type = typeof(T);
            if (!_components.TryGetValue(type, out Dictionary<uint, object> componentSet))
            {
                componentSet = new Dictionary<uint, object>();
                _components.Add(type, componentSet);
            }

            componentSet[entity.Index] = component;
            return component;
        }
    }

    public T GetComponent<T>(EntityId entity) where T : class
    {
        lock (_gate)
        {
            ThrowIfDisposed();
            if (!IsAliveLocked(entity))
                return null;

            if (_components.TryGetValue(typeof(T), out Dictionary<uint, object> componentSet) &&
                componentSet.TryGetValue(entity.Index, out object component))
                return (T)component;
            return null;
        }
    }

    public bool RemoveComponent<T>(EntityId entity) where T : class
    {
        lock (_gate)
        {
            ThrowIfDisposed();
            if (!IsAliveLocked(entity))
                throw new InvalidOperationException($"Entity {entity} is not alive.");
            return _components.TryGetValue(typeof(T), out Dictionary<uint, object> componentSet) &&
                   componentSet.Remove(entity.Index);
        }
    }

    public IReadOnlyList<EntityId> GetEntitiesWith<T>() where T : class
    {
        lock (_gate)
        {
            ThrowIfDisposed();
            if (!_components.TryGetValue(typeof(T), out Dictionary<uint, object> componentSet))
                return Array.Empty<EntityId>();

            var result = new List<EntityId>();
            foreach (uint index in componentSet.Keys.OrderBy(index => index))
            {
                if (_alive.Contains(index))
                    result.Add(new EntityId(index, _generations[(int)index]));
            }
            return result;
        }
    }

    public IReadOnlyList<(EntityId Entity, T Component)> Query<T>() where T : class
    {
        lock (_gate)
        {
            ThrowIfDisposed();
            if (!_components.TryGetValue(typeof(T), out Dictionary<uint, object> componentSet))
                return Array.Empty<(EntityId, T)>();

            var result = new List<(EntityId, T)>();
            foreach ((uint index, object value) in componentSet.OrderBy(pair => pair.Key))
            {
                if (_alive.Contains(index))
                    result.Add((new EntityId(index, _generations[(int)index]), (T)value));
            }
            return result;
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed)
                return;
            _disposed = true;
            _components.Clear();
            _alive.Clear();
            _freeIndices.Clear();
        }
    }

    private bool IsAliveLocked(EntityId entity)
    {
        return entity.Index < (uint)_generations.Count &&
               _alive.Contains(entity.Index) &&
               _generations[(int)entity.Index] == entity.Generation;
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(EntityWorld));
    }
}
