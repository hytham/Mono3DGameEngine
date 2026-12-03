using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;

namespace Mono3DGameEngine.Physics;

/// <summary>
/// Base class for all colliders
/// </summary>
public abstract class Collider : Scene.Component
{
    private int _layer;

    public bool IsTrigger { get; set; } = false;
    public Vector3 Center { get; set; } = Vector3.Zero;

    /// <summary>The collision layer assigned to this collider, from 0 through 31.</summary>
    public int Layer
    {
        get => _layer;
        set
        {
            if (value < 0 || value > 31)
                throw new ArgumentOutOfRangeException(nameof(value), "Collision layer must be between 0 and 31.");
            _layer = value;
        }
    }

    /// <summary>Layers this collider can contact. Both colliders must include the other's layer.</summary>
    public uint CollisionMask { get; set; } = uint.MaxValue;

    /// <summary>Raised when this collider begins overlapping a non-trigger collider.</summary>
    public event Action<Collider> CollisionEnter;
    /// <summary>Raised on each collision check while this collider overlaps a non-trigger collider.</summary>
    public event Action<Collider> CollisionStay;
    /// <summary>Raised when this collider stops overlapping a non-trigger collider.</summary>
    public event Action<Collider> CollisionExit;
    /// <summary>Raised when this collider begins overlapping a trigger collider.</summary>
    public event Action<Collider> TriggerEnter;
    /// <summary>Raised on each collision check while this collider overlaps a trigger collider.</summary>
    public event Action<Collider> TriggerStay;
    /// <summary>Raised when this collider stops overlapping a trigger collider.</summary>
    public event Action<Collider> TriggerExit;
    
    /// <summary>
    /// Check if this collider intersects with another
    /// </summary>
    public abstract bool Intersects(Collider other);
    
    /// <summary>
    /// Get the bounding box of this collider
    /// </summary>
    public abstract BoundingBox GetBoundingBox();
    
    /// <summary>
    /// Get the bounding sphere of this collider
    /// </summary>
    public abstract BoundingSphere GetBoundingSphere();

    internal void NotifyOverlapEnter(Collider other, bool isTrigger)
    {
        if (isTrigger)
            TriggerEnter?.Invoke(other);
        else
            CollisionEnter?.Invoke(other);
    }

    internal void NotifyOverlapStay(Collider other, bool isTrigger)
    {
        if (isTrigger)
            TriggerStay?.Invoke(other);
        else
            CollisionStay?.Invoke(other);
    }

    internal void NotifyOverlapExit(Collider other, bool isTrigger)
    {
        if (isTrigger)
            TriggerExit?.Invoke(other);
        else
            CollisionExit?.Invoke(other);
    }
}

/// <summary>
/// Box-shaped collider
/// </summary>
public class BoxCollider : Collider
{
    private Vector3 _size = Vector3.One;

    public Vector3 Size
    {
        get => _size;
        set
        {
            if (!float.IsFinite(value.X) || !float.IsFinite(value.Y) || !float.IsFinite(value.Z) ||
                value.X <= 0f || value.Y <= 0f || value.Z <= 0f)
                throw new ArgumentOutOfRangeException(nameof(value), "Box dimensions must be finite and greater than zero.");
            _size = value;
        }
    }
    
    public override BoundingBox GetBoundingBox()
    {
        Matrix world = Transform.WorldMatrix;
        Vector3 worldCenter = Vector3.Transform(Center, world);
        Vector3 halfSize = Size / 2;

        Vector3 halfX = Vector3.TransformNormal(new Vector3(halfSize.X, 0f, 0f), world);
        Vector3 halfY = Vector3.TransformNormal(new Vector3(0f, halfSize.Y, 0f), world);
        Vector3 halfZ = Vector3.TransformNormal(new Vector3(0f, 0f, halfSize.Z), world);
        Vector3 extent = new Vector3(
            Math.Abs(halfX.X) + Math.Abs(halfY.X) + Math.Abs(halfZ.X),
            Math.Abs(halfX.Y) + Math.Abs(halfY.Y) + Math.Abs(halfZ.Y),
            Math.Abs(halfX.Z) + Math.Abs(halfY.Z) + Math.Abs(halfZ.Z));

        return new BoundingBox(
            worldCenter - extent,
            worldCenter + extent
        );
    }
    
    public override BoundingSphere GetBoundingSphere()
    {
        BoundingBox bounds = GetBoundingBox();
        Vector3 worldCenter = (bounds.Min + bounds.Max) / 2f;
        float radius = Vector3.Distance(worldCenter, bounds.Max);
        
        return new BoundingSphere(worldCenter, radius);
    }
    
    public override bool Intersects(Collider other)
    {
        if (other is BoxCollider box)
        {
            return GetBoundingBox().Intersects(box.GetBoundingBox());
        }
        else if (other is SphereCollider sphere)
        {
            return GetBoundingBox().Intersects(sphere.GetBoundingSphere());
        }
        
        return false;
    }
}

/// <summary>
/// Sphere-shaped collider
/// </summary>
public class SphereCollider : Collider
{
    private float _radius = 0.5f;

    public float Radius
    {
        get => _radius;
        set
        {
            if (!float.IsFinite(value) || value <= 0f)
                throw new ArgumentOutOfRangeException(nameof(value), "Sphere radius must be finite and greater than zero.");
            _radius = value;
        }
    }
    
    public override BoundingBox GetBoundingBox()
    {
        BoundingSphere sphere = GetBoundingSphere();
        Vector3 radiusVector = new Vector3(sphere.Radius);
        
        return new BoundingBox(
            sphere.Center - radiusVector,
            sphere.Center + radiusVector
        );
    }
    
    public override BoundingSphere GetBoundingSphere()
    {
        Matrix world = Transform.WorldMatrix;
        Vector3 worldCenter = Vector3.Transform(Center, world);
        float scaleX = Vector3.TransformNormal(Vector3.Right, world).Length();
        float scaleY = Vector3.TransformNormal(Vector3.Up, world).Length();
        float scaleZ = Vector3.TransformNormal(Vector3.Backward, world).Length();
        return new BoundingSphere(worldCenter, Radius * Math.Max(scaleX, Math.Max(scaleY, scaleZ)));
    }
    
    public override bool Intersects(Collider other)
    {
        if (other is SphereCollider sphere)
        {
            return GetBoundingSphere().Intersects(sphere.GetBoundingSphere());
        }
        else if (other is BoxCollider box)
        {
            return GetBoundingSphere().Intersects(box.GetBoundingBox());
        }
        
        return false;
    }
}

/// <summary>
/// Simple rigidbody for physics simulation
/// </summary>
public class Rigidbody : Scene.Component
{
    private float _mass = 1f;
    private float _drag;
    private float _angularDrag;
    private float _restitution;
    private float _staticFriction = 0.6f;
    private float _dynamicFriction = 0.4f;
    private Vector3 _velocity;
    private Vector3 _angularVelocity;
    private Vector3 _gravity = new Vector3(0f, -9.81f, 0f);
    private Vector3 _accumulatedForce;
    private Vector3 _accumulatedTorque;

    public Vector3 Velocity
    {
        get => _velocity;
        set
        {
            ValidateVector(value, nameof(value));
            _velocity = value;
        }
    }
    public Vector3 AngularVelocity
    {
        get => _angularVelocity;
        set
        {
            ValidateVector(value, nameof(value));
            _angularVelocity = value;
        }
    }
    public float Mass
    {
        get => _mass;
        set
        {
            if (!float.IsFinite(value) || value <= 0f)
                throw new ArgumentOutOfRangeException(nameof(value), "Mass must be finite and greater than zero.");
            _mass = value;
        }
    }
    public float StaticFriction
    {
        get => _staticFriction;
        set => _staticFriction = ValidateCoefficient(value, nameof(value));
    }
    public float DynamicFriction
    {
        get => _dynamicFriction;
        set => _dynamicFriction = ValidateCoefficient(value, nameof(value));
    }
    public float Drag
    {
        get => _drag;
        set => _drag = ValidateDrag(value, nameof(value));
    }
    public float AngularDrag
    {
        get => _angularDrag;
        set => _angularDrag = ValidateDrag(value, nameof(value));
    }
    public float Restitution
    {
        get => _restitution;
        set
        {
            if (!float.IsFinite(value) || value < 0f || value > 1f)
                throw new ArgumentOutOfRangeException(nameof(value), "Restitution must be between zero and one.");
            _restitution = value;
        }
    }
    public bool UseGravity { get; set; } = true;
    public bool IsKinematic { get; set; } = false;
    
    public Vector3 Gravity
    {
        get => _gravity;
        set
        {
            ValidateVector(value, nameof(value));
            _gravity = value;
        }
    }
    
    public override void Update(GameTime gameTime)
    {
        if (IsKinematic)
        {
            _accumulatedForce = Vector3.Zero;
            _accumulatedTorque = Vector3.Zero;
            return;
        }
        
        float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (!float.IsFinite(deltaTime) || deltaTime < 0f)
            throw new ArgumentOutOfRangeException(nameof(gameTime), "Elapsed time must be finite and non-negative.");
        if (deltaTime == 0f)
            return;
        
        Vector3 acceleration = _accumulatedForce / Mass;
        if (UseGravity)
            acceleration += Gravity;

        Velocity += acceleration * deltaTime;
        AngularVelocity += (_accumulatedTorque / Mass) * deltaTime;
        Velocity *= (float)Math.Exp(-Drag * deltaTime);
        AngularVelocity *= (float)Math.Exp(-AngularDrag * deltaTime);
        _accumulatedForce = Vector3.Zero;
        _accumulatedTorque = Vector3.Zero;
        
        // Update position
        Transform.Position += Velocity * deltaTime;
        
        // Update rotation
        if (AngularVelocity.Length() > 0)
        {
            float angle = AngularVelocity.Length() * deltaTime;
            Vector3 axis = Vector3.Normalize(AngularVelocity);
            Quaternion rotation = Quaternion.CreateFromAxisAngle(axis, angle);
            Transform.Rotation = rotation * Transform.Rotation;
        }
    }
    
    /// <summary>
    /// Accumulate a force, integrated as acceleration during the next update.
    /// </summary>
    public void AddForce(Vector3 force)
    {
        ValidateVector(force, nameof(force));
        _accumulatedForce += force;
    }
    
    /// <summary>
    /// Apply an instantaneous impulse to the rigidbody.
    /// </summary>
    public void AddImpulse(Vector3 impulse)
    {
        ValidateVector(impulse, nameof(impulse));
        Velocity += impulse / Mass;
    }
    
    /// <summary>
    /// Apply torque to the rigidbody
    /// </summary>
    public void AddTorque(Vector3 torque)
    {
        ValidateVector(torque, nameof(torque));
        _accumulatedTorque += torque;
    }

    private static float ValidateDrag(float drag, string parameterName)
    {
        if (!float.IsFinite(drag) || drag < 0f)
            throw new ArgumentOutOfRangeException(parameterName, "Drag must be finite and non-negative.");
        return drag;
    }

    private static float ValidateCoefficient(float coefficient, string parameterName)
    {
        if (!float.IsFinite(coefficient) || coefficient < 0f)
            throw new ArgumentOutOfRangeException(parameterName, "Friction must be finite and non-negative.");
        return coefficient;
    }

    private static void ValidateVector(Vector3 value, string parameterName)
    {
        if (!float.IsFinite(value.X) || !float.IsFinite(value.Y) || !float.IsFinite(value.Z))
            throw new ArgumentOutOfRangeException(parameterName, "Vector values must be finite.");
    }
}

/// <summary>
/// Physics manager for collision detection, overlap events, raycasts, and basic collision response.
/// </summary>
public class PhysicsWorld
{
    private List<Collider> _colliders = new List<Collider>();
    private Dictionary<ColliderPair, bool> _activeOverlaps = new Dictionary<ColliderPair, bool>();
    private float _accumulatedTime;
    private float _fixedTimeStep = 1f / 60f;
    private int _maxSubsteps = 8;

    public float FixedTimeStep
    {
        get => _fixedTimeStep;
        set
        {
            if (!float.IsFinite(value) || value <= 0f)
                throw new ArgumentOutOfRangeException(nameof(value), "Fixed time step must be finite and greater than zero.");
            _fixedTimeStep = value;
            _accumulatedTime = Math.Min(_accumulatedTime, _fixedTimeStep * _maxSubsteps);
        }
    }

    public int MaxSubsteps
    {
        get => _maxSubsteps;
        set
        {
            if (value <= 0)
                throw new ArgumentOutOfRangeException(nameof(value), "Maximum substeps must be greater than zero.");
            _maxSubsteps = value;
            _accumulatedTime = Math.Min(_accumulatedTime, _fixedTimeStep * _maxSubsteps);
        }
    }

    public float InterpolationAlpha => _accumulatedTime / _fixedTimeStep;
    
    public void RegisterCollider(Collider collider)
    {
        if (collider == null)
            throw new ArgumentNullException(nameof(collider));
        if (collider.GameObject == null)
            throw new InvalidOperationException("A collider must be attached to a GameObject before it can be registered.");

        if (!_colliders.Contains(collider))
        {
            _colliders.Add(collider);
        }
    }
    
    public void UnregisterCollider(Collider collider)
    {
        _colliders.Remove(collider);
    }

    /// <summary>
    /// Advance registered rigidbodies and collision checks using a bounded fixed timestep.
    /// Excess elapsed time beyond MaxSubsteps is discarded to avoid an unbounded catch-up spiral.
    /// </summary>
    public int Step(float deltaTime)
    {
        if (!float.IsFinite(deltaTime) || deltaTime < 0f)
            throw new ArgumentOutOfRangeException(nameof(deltaTime), "Elapsed time must be finite and non-negative.");
        if (deltaTime == 0f)
            return 0;

        _accumulatedTime = Math.Min(
            _accumulatedTime + deltaTime,
            _fixedTimeStep * _maxSubsteps);

        int steps = 0;
        var updatedBodies = new HashSet<Rigidbody>();
        while (_accumulatedTime >= _fixedTimeStep && steps < _maxSubsteps)
        {
            updatedBodies.Clear();
            foreach (Collider collider in _colliders)
            {
                if (!IsCollisionActive(collider))
                    continue;

                Rigidbody body = collider.GameObject.GetComponent<Rigidbody>();
                if (body != null && updatedBodies.Add(body))
                    body.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(_fixedTimeStep)));
            }

            CheckCollisions();
            _accumulatedTime -= _fixedTimeStep;
            steps++;
        }

        return steps;
    }
    
    /// <summary>
    /// Check for collisions between all registered colliders
    /// </summary>
    public void CheckCollisions()
    {
        Collider[] colliders = _colliders.ToArray();
        var overlaps = new Dictionary<ColliderPair, bool>();
        var candidatePairs = new HashSet<ColliderPair>();
        const float cellSize = 10f;
        var grid = new Dictionary<(int X, int Y, int Z), List<Collider>>();

        foreach (Collider collider in colliders)
        {
            if (!IsCollisionActive(collider))
                continue;

            BoundingBox bounds = collider.GetBoundingBox();
            int minX = (int)Math.Floor(bounds.Min.X / cellSize);
            int minY = (int)Math.Floor(bounds.Min.Y / cellSize);
            int minZ = (int)Math.Floor(bounds.Min.Z / cellSize);
            int maxX = (int)Math.Floor(bounds.Max.X / cellSize);
            int maxY = (int)Math.Floor(bounds.Max.Y / cellSize);
            int maxZ = (int)Math.Floor(bounds.Max.Z / cellSize);

            for (int x = minX; x <= maxX; x++)
            {
                for (int y = minY; y <= maxY; y++)
                {
                    for (int z = minZ; z <= maxZ; z++)
                    {
                        var key = (x, y, z);
                        if (!grid.TryGetValue(key, out List<Collider> bucket))
                        {
                            bucket = new List<Collider>();
                            grid.Add(key, bucket);
                        }
                        bucket.Add(collider);
                    }
                }
            }
        }

        foreach (List<Collider> bucket in grid.Values)
        {
            for (int i = 0; i < bucket.Count; i++)
            {
                Collider first = bucket[i];
                for (int j = i + 1; j < bucket.Count; j++)
                {
                    Collider second = bucket[j];
                    if (!ReferenceEquals(first.GameObject, second.GameObject))
                        candidatePairs.Add(new ColliderPair(first, second));
                }
            }
        }

        foreach (ColliderPair pair in candidatePairs)
        {
            Collider first = pair.First;
            Collider second = pair.Second;
            if (!IsCollisionActive(first) || !IsCollisionActive(second) ||
                !CanCollide(first, second) || !first.Intersects(second))
                continue;

            bool isTrigger = first.IsTrigger || second.IsTrigger;
            overlaps.Add(pair, isTrigger);

            if (_activeOverlaps.TryGetValue(pair, out bool wasTrigger) && wasTrigger == isTrigger)
            {
                first.NotifyOverlapStay(second, isTrigger);
                second.NotifyOverlapStay(first, isTrigger);
            }
            else
            {
                if (_activeOverlaps.TryGetValue(pair, out wasTrigger))
                    NotifyExit(first, second, wasTrigger);

                first.NotifyOverlapEnter(second, isTrigger);
                second.NotifyOverlapEnter(first, isTrigger);
            }

            if (!isTrigger)
                ResolveCollision(first, second);
        }

        foreach (KeyValuePair<ColliderPair, bool> activeOverlap in _activeOverlaps)
        {
            if (!overlaps.ContainsKey(activeOverlap.Key))
                NotifyExit(activeOverlap.Key.First, activeOverlap.Key.Second, activeOverlap.Value);
        }

        _activeOverlaps = overlaps;
    }

    private static void ResolveCollision(Collider first, Collider second)
    {
        if (!TryGetContact(first, second, out Vector3 normal, out float penetration))
            return;

        Rigidbody firstBody = first.GameObject?.GetComponent<Rigidbody>();
        Rigidbody secondBody = second.GameObject?.GetComponent<Rigidbody>();
        float firstInverseMass = GetInverseMass(firstBody);
        float secondInverseMass = GetInverseMass(secondBody);
        float totalInverseMass = firstInverseMass + secondInverseMass;
        if (totalInverseMass == 0f)
            return;

        const float penetrationSlop = 0.001f;
        const float correctionPercent = 0.8f;
        float correctionMagnitude = Math.Max(penetration - penetrationSlop, 0f) * correctionPercent / totalInverseMass;
        Vector3 correction = normal * correctionMagnitude;
        if (firstInverseMass > 0f)
            first.Transform.Position -= correction * firstInverseMass;
        if (secondInverseMass > 0f)
            second.Transform.Position += correction * secondInverseMass;

        Vector3 firstVelocity = firstBody == null ? Vector3.Zero : firstBody.Velocity;
        Vector3 secondVelocity = secondBody == null ? Vector3.Zero : secondBody.Velocity;
        float velocityAlongNormal = Vector3.Dot(secondVelocity - firstVelocity, normal);
        if (velocityAlongNormal >= 0f)
            return;

        float restitution = Math.Max(firstBody?.Restitution ?? 0f, secondBody?.Restitution ?? 0f);
        float impulseMagnitude = -(1f + restitution) * velocityAlongNormal / totalInverseMass;
        Vector3 impulse = normal * impulseMagnitude;
        if (firstInverseMass > 0f)
            firstBody.Velocity -= impulse * firstInverseMass;
        if (secondInverseMass > 0f)
            secondBody.Velocity += impulse * secondInverseMass;

        Vector3 relativeVelocity = secondVelocity - firstVelocity;
        Vector3 tangent = relativeVelocity - Vector3.Dot(relativeVelocity, normal) * normal;
        if (tangent.LengthSquared() <= 1e-10f)
            return;

        tangent.Normalize();
        float frictionImpulseMagnitude = -Vector3.Dot(relativeVelocity, tangent) / totalInverseMass;
        float staticFriction = (float)Math.Sqrt(
            (firstBody?.StaticFriction ?? 0.6f) * (secondBody?.StaticFriction ?? 0.6f));
        if (Math.Abs(frictionImpulseMagnitude) > impulseMagnitude * staticFriction)
        {
            float dynamicFriction = (float)Math.Sqrt(
                (firstBody?.DynamicFriction ?? 0.4f) * (secondBody?.DynamicFriction ?? 0.4f));
            frictionImpulseMagnitude = -impulseMagnitude * dynamicFriction;
        }

        Vector3 frictionImpulse = tangent * frictionImpulseMagnitude;
        if (firstInverseMass > 0f)
            firstBody.Velocity -= frictionImpulse * firstInverseMass;
        if (secondInverseMass > 0f)
            secondBody.Velocity += frictionImpulse * secondInverseMass;
    }

    private static float GetInverseMass(Rigidbody body) =>
        body == null || body.IsKinematic ? 0f : 1f / body.Mass;

    private static bool TryGetContact(Collider first, Collider second, out Vector3 normal, out float penetration)
    {
        if (first is SphereCollider firstSphere && second is SphereCollider secondSphere)
        {
            Vector3 delta = secondSphere.GetBoundingSphere().Center - firstSphere.GetBoundingSphere().Center;
            float distance = delta.Length();
            float sumRadii = firstSphere.Radius + secondSphere.Radius;
            if (distance >= sumRadii)
            {
                normal = Vector3.Zero;
                penetration = 0f;
                return false;
            }

            normal = distance > 0f ? delta / distance : Vector3.Right;
            penetration = sumRadii - distance;
            return true;
        }

        if (first is SphereCollider sphere && second is BoxCollider box)
            return TryGetSphereBoxContact(sphere, box, out normal, out penetration);

        if (first is BoxCollider firstBox && second is SphereCollider otherSphere)
        {
            bool intersects = TryGetSphereBoxContact(otherSphere, firstBox, out normal, out penetration);
            normal = -normal;
            return intersects;
        }

        BoundingBox firstBounds = first.GetBoundingBox();
        BoundingBox secondBounds = second.GetBoundingBox();
        Vector3 overlap = Vector3.Min(firstBounds.Max, secondBounds.Max) - Vector3.Max(firstBounds.Min, secondBounds.Min);
        if (overlap.X <= 0f || overlap.Y <= 0f || overlap.Z <= 0f)
        {
            normal = Vector3.Zero;
            penetration = 0f;
            return false;
        }

        Vector3 centerDelta = (secondBounds.Min + secondBounds.Max) - (firstBounds.Min + firstBounds.Max);
        if (overlap.X <= overlap.Y && overlap.X <= overlap.Z)
        {
            normal = new Vector3(centerDelta.X >= 0f ? 1f : -1f, 0f, 0f);
            penetration = overlap.X;
        }
        else if (overlap.Y <= overlap.Z)
        {
            normal = new Vector3(0f, centerDelta.Y >= 0f ? 1f : -1f, 0f);
            penetration = overlap.Y;
        }
        else
        {
            normal = new Vector3(0f, 0f, centerDelta.Z >= 0f ? 1f : -1f);
            penetration = overlap.Z;
        }

        return true;
    }

    private static bool TryGetSphereBoxContact(
        SphereCollider sphere,
        BoxCollider box,
        out Vector3 normal,
        out float penetration)
    {
        BoundingSphere sphereBounds = sphere.GetBoundingSphere();
        BoundingBox boxBounds = box.GetBoundingBox();
        Vector3 closest = Vector3.Clamp(sphereBounds.Center, boxBounds.Min, boxBounds.Max);
        Vector3 delta = closest - sphereBounds.Center;
        float distance = delta.Length();
        if (distance >= sphereBounds.Radius)
        {
            normal = Vector3.Zero;
            penetration = 0f;
            return false;
        }

        if (distance > 0f)
        {
            normal = delta / distance;
            penetration = sphereBounds.Radius - distance;
            return true;
        }

        float left = sphereBounds.Center.X - boxBounds.Min.X;
        float right = boxBounds.Max.X - sphereBounds.Center.X;
        float down = sphereBounds.Center.Y - boxBounds.Min.Y;
        float up = boxBounds.Max.Y - sphereBounds.Center.Y;
        float back = sphereBounds.Center.Z - boxBounds.Min.Z;
        float forward = boxBounds.Max.Z - sphereBounds.Center.Z;
        float faceDistance = Math.Min(Math.Min(Math.Min(left, right), Math.Min(down, up)), Math.Min(back, forward));

        if (faceDistance == left)
            normal = Vector3.Right;
        else if (faceDistance == right)
            normal = Vector3.Left;
        else if (faceDistance == down)
            normal = Vector3.Up;
        else if (faceDistance == up)
            normal = Vector3.Down;
        else if (faceDistance == back)
            normal = Vector3.Forward;
        else
            normal = Vector3.Backward;

        penetration = sphereBounds.Radius + faceDistance;
        return true;
    }

    private static bool IsCollisionActive(Collider collider) =>
        collider.IsEnabled && collider.GameObject != null &&
        collider.GameObject.IsActive && !collider.GameObject.IsDestroyed;

    private static bool IsIncludedInLayerMask(Collider collider, uint layerMask) =>
        (layerMask & (1u << collider.Layer)) != 0;

    private static bool CanCollide(Collider first, Collider second) =>
        (first.CollisionMask & (1u << second.Layer)) != 0 &&
        (second.CollisionMask & (1u << first.Layer)) != 0;

    private static void NotifyExit(Collider first, Collider second, bool isTrigger)
    {
        first.NotifyOverlapExit(second, isTrigger);
        second.NotifyOverlapExit(first, isTrigger);
    }

    private readonly struct ColliderPair : IEquatable<ColliderPair>
    {
        public Collider First { get; }
        public Collider Second { get; }

        public ColliderPair(Collider first, Collider second)
        {
            First = first;
            Second = second;
        }

        public bool Equals(ColliderPair other) =>
            (ReferenceEquals(First, other.First) && ReferenceEquals(Second, other.Second)) ||
            (ReferenceEquals(First, other.Second) && ReferenceEquals(Second, other.First));

        public override bool Equals(object obj) => obj is ColliderPair other && Equals(other);

        public override int GetHashCode() =>
            RuntimeHelpers.GetHashCode(First) ^ RuntimeHelpers.GetHashCode(Second);
    }
    
    /// <summary>
    /// Raycast against colliders whose layers are included in the query mask.
    /// </summary>
    public bool Raycast(
        Ray ray,
        out RaycastHit hit,
        float maxDistance = float.MaxValue,
        uint layerMask = uint.MaxValue)
    {
        if (maxDistance < 0f || float.IsNaN(maxDistance))
            throw new ArgumentOutOfRangeException(nameof(maxDistance), "Maximum distance must be non-negative.");
        float directionLengthSquared = ray.Direction.LengthSquared();
        if (!IsFinite(ray.Position) || !IsFinite(ray.Direction) ||
            !float.IsFinite(directionLengthSquared) || directionLengthSquared <= 0f)
            throw new ArgumentException("Ray origin and direction must be finite, and direction must be non-zero.", nameof(ray));

        Ray normalizedRay = new Ray(ray.Position, Vector3.Normalize(ray.Direction));

        hit = new RaycastHit();
        float closestDistance = maxDistance;
        bool foundHit = false;
        
        foreach (var collider in _colliders)
        {
            if (!IsCollisionActive(collider) || !IsIncludedInLayerMask(collider, layerMask))
                continue;

            BoundingSphere sphere = collider is SphereCollider sphereCollider
                ? sphereCollider.GetBoundingSphere()
                : default;
            float? distance = collider is SphereCollider
                ? normalizedRay.Intersects(sphere)
                : normalizedRay.Intersects(collider.GetBoundingBox());
            
            if (distance.HasValue && distance.Value <= closestDistance)
            {
                closestDistance = distance.Value;
                hit.Distance = distance.Value;
                hit.Point = normalizedRay.Position + normalizedRay.Direction * distance.Value;
                hit.Collider = collider;
                hit.Normal = collider is SphereCollider
                    ? Vector3.Normalize(hit.Point - sphere.Center)
                    : GetBoxSurfaceNormal(collider.GetBoundingBox(), hit.Point);
                foundHit = true;
            }
        }
        
        return foundHit;
    }

    /// <summary>
    /// Sweep a sphere through the world and return the closest matching collider.
    /// </summary>
    public bool SphereCast(
        Vector3 origin,
        float radius,
        Vector3 direction,
        out RaycastHit hit,
        float maxDistance = float.MaxValue,
        uint layerMask = uint.MaxValue)
    {
        if (!IsFinite(origin) || !IsFinite(direction) ||
            !float.IsFinite(radius) || radius <= 0f)
            throw new ArgumentOutOfRangeException(nameof(origin), "Sphere cast origin, direction, and radius must be finite; radius must be greater than zero.");

        float directionLengthSquared = direction.LengthSquared();
        if (!float.IsFinite(directionLengthSquared) || directionLengthSquared <= 0f)
            throw new ArgumentOutOfRangeException(nameof(direction), "Sweep direction must be non-zero.");
        if (!float.IsFinite(maxDistance) || maxDistance < 0f)
            throw new ArgumentOutOfRangeException(nameof(maxDistance), "Maximum distance must be finite and non-negative.");

        Ray ray = new Ray(origin, Vector3.Normalize(direction));
        hit = new RaycastHit();
        float closestDistance = maxDistance;
        bool foundHit = false;

        foreach (Collider collider in _colliders)
        {
            if (!IsCollisionActive(collider) || !IsIncludedInLayerMask(collider, layerMask))
                continue;

            float? distance;
            Vector3 normal;
            if (collider is SphereCollider sphereCollider)
            {
                BoundingSphere target = sphereCollider.GetBoundingSphere();
                BoundingSphere expanded = new BoundingSphere(target.Center, target.Radius + radius);
                distance = ray.Intersects(expanded);
                if (!distance.HasValue)
                    continue;

                Vector3 point = ray.Position + ray.Direction * distance.Value;
                normal = Vector3.Normalize(point - target.Center);
            }
            else
            {
                BoundingBox target = collider.GetBoundingBox();
                BoundingBox expanded = new BoundingBox(
                    target.Min - new Vector3(radius),
                    target.Max + new Vector3(radius));
                distance = ray.Intersects(expanded);
                if (!distance.HasValue)
                    continue;

                Vector3 point = ray.Position + ray.Direction * distance.Value;
                normal = GetBoxSurfaceNormal(expanded, point);
            }

            if (distance.Value <= closestDistance)
            {
                closestDistance = distance.Value;
                hit.Distance = distance.Value;
                hit.Point = ray.Position + ray.Direction * distance.Value;
                hit.Collider = collider;
                hit.Normal = normal;
                foundHit = true;
            }
        }

        return foundHit;
    }

    /// <summary>
    /// Sweep an axis-aligned box through the world and return the closest matching collider.
    /// </summary>
    public bool BoxCast(
        BoundingBox box,
        Vector3 direction,
        out RaycastHit hit,
        float maxDistance = float.MaxValue,
        uint layerMask = uint.MaxValue)
    {
        if (!IsFinite(box.Min) || !IsFinite(box.Max) ||
            box.Min.X > box.Max.X || box.Min.Y > box.Max.Y || box.Min.Z > box.Max.Z)
            throw new ArgumentOutOfRangeException(nameof(box), "Box bounds must be finite and minimum must not exceed maximum.");
        if (!IsFinite(direction) || direction.LengthSquared() <= 0f)
            throw new ArgumentOutOfRangeException(nameof(direction), "Sweep direction must be finite and non-zero.");
        if (!float.IsFinite(maxDistance) || maxDistance < 0f)
            throw new ArgumentOutOfRangeException(nameof(maxDistance), "Maximum distance must be finite and non-negative.");

        Vector3 origin = (box.Min + box.Max) * 0.5f;
        Vector3 halfExtents = (box.Max - box.Min) * 0.5f;
        Ray ray = new Ray(origin, Vector3.Normalize(direction));
        hit = new RaycastHit();
        float closestDistance = maxDistance;
        bool foundHit = false;

        foreach (Collider collider in _colliders)
        {
            if (!IsCollisionActive(collider) || !IsIncludedInLayerMask(collider, layerMask))
                continue;

            BoundingBox target = collider.GetBoundingBox();
            BoundingBox expanded = new BoundingBox(
                target.Min - halfExtents,
                target.Max + halfExtents);
            float? distance = ray.Intersects(expanded);
            if (!distance.HasValue || distance.Value > closestDistance)
                continue;

            Vector3 point = ray.Position + ray.Direction * distance.Value;
            closestDistance = distance.Value;
            hit.Distance = distance.Value;
            hit.Point = point;
            hit.Collider = collider;
            hit.Normal = GetBoxSurfaceNormal(expanded, point);
            foundHit = true;
        }

        return foundHit;
    }

    /// <summary>
    /// Return active colliders whose bounds intersect the query sphere.
    /// </summary>
    public List<Collider> OverlapSphere(BoundingSphere sphere, uint layerMask = uint.MaxValue)
    {
        if (!IsFinite(sphere.Center) || !float.IsFinite(sphere.Radius) || sphere.Radius < 0f)
            throw new ArgumentOutOfRangeException(nameof(sphere), "Sphere center and radius must be finite, and radius must be non-negative.");

        var overlaps = new List<Collider>();
        foreach (Collider collider in _colliders)
        {
            if (IsCollisionActive(collider) && IsIncludedInLayerMask(collider, layerMask) &&
                IntersectsQuerySphere(collider, sphere))
                overlaps.Add(collider);
        }

        return overlaps;
    }

    /// <summary>
    /// Return active colliders whose bounds intersect the query box.
    /// </summary>
    public List<Collider> OverlapBox(BoundingBox box, uint layerMask = uint.MaxValue)
    {
        if (!IsFinite(box.Min) || !IsFinite(box.Max) ||
            box.Min.X > box.Max.X || box.Min.Y > box.Max.Y || box.Min.Z > box.Max.Z)
            throw new ArgumentOutOfRangeException(nameof(box), "Box bounds must be finite and minimum must not exceed maximum.");

        var overlaps = new List<Collider>();
        foreach (Collider collider in _colliders)
        {
            if (IsCollisionActive(collider) && IsIncludedInLayerMask(collider, layerMask) &&
                IntersectsQueryBox(collider, box))
                overlaps.Add(collider);
        }

        return overlaps;
    }

    private static bool IntersectsQuerySphere(Collider collider, BoundingSphere sphere) =>
        collider is SphereCollider sphereCollider
            ? sphereCollider.GetBoundingSphere().Intersects(sphere)
            : collider.GetBoundingBox().Intersects(sphere);

    private static bool IntersectsQueryBox(Collider collider, BoundingBox box) =>
        collider is SphereCollider sphereCollider
            ? sphereCollider.GetBoundingSphere().Intersects(box)
            : collider.GetBoundingBox().Intersects(box);

    private static bool IsFinite(Vector3 vector) =>
        float.IsFinite(vector.X) && float.IsFinite(vector.Y) && float.IsFinite(vector.Z);

    private static Vector3 GetBoxSurfaceNormal(BoundingBox box, Vector3 point)
    {
        float minDistance = Math.Abs(point.X - box.Min.X);
        Vector3 normal = Vector3.Left;

        float distance = Math.Abs(point.X - box.Max.X);
        if (distance < minDistance)
        {
            minDistance = distance;
            normal = Vector3.Right;
        }

        distance = Math.Abs(point.Y - box.Min.Y);
        if (distance < minDistance)
        {
            minDistance = distance;
            normal = Vector3.Down;
        }

        distance = Math.Abs(point.Y - box.Max.Y);
        if (distance < minDistance)
        {
            minDistance = distance;
            normal = Vector3.Up;
        }

        distance = Math.Abs(point.Z - box.Min.Z);
        if (distance < minDistance)
        {
            minDistance = distance;
            normal = Vector3.Backward;
        }

        distance = Math.Abs(point.Z - box.Max.Z);
        if (distance < minDistance)
            normal = Vector3.Forward;

        return normal;
    }
}

/// <summary>
/// Information about a raycast hit
/// </summary>
public struct RaycastHit
{
    public Collider Collider;
    public Vector3 Point;
    public Vector3 Normal;
    public float Distance;
}
