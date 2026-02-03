using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace Mono3DGameEngine.Physics;

/// <summary>
/// Base class for all colliders
/// </summary>
public abstract class Collider : Scene.Component
{
    public bool IsTrigger { get; set; } = false;
    public Vector3 Center { get; set; } = Vector3.Zero;
    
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
}

/// <summary>
/// Box-shaped collider
/// </summary>
public class BoxCollider : Collider
{
    public Vector3 Size { get; set; } = Vector3.One;
    
    public override BoundingBox GetBoundingBox()
    {
        Vector3 worldCenter = Transform.Position + Center;
        Vector3 halfSize = Size / 2;
        
        return new BoundingBox(
            worldCenter - halfSize,
            worldCenter + halfSize
        );
    }
    
    public override BoundingSphere GetBoundingSphere()
    {
        Vector3 worldCenter = Transform.Position + Center;
        float radius = Size.Length() / 2;
        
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
    public float Radius { get; set; } = 0.5f;
    
    public override BoundingBox GetBoundingBox()
    {
        Vector3 worldCenter = Transform.Position + Center;
        Vector3 radiusVector = new Vector3(Radius);
        
        return new BoundingBox(
            worldCenter - radiusVector,
            worldCenter + radiusVector
        );
    }
    
    public override BoundingSphere GetBoundingSphere()
    {
        Vector3 worldCenter = Transform.Position + Center;
        return new BoundingSphere(worldCenter, Radius);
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
    public Vector3 Velocity { get; set; } = Vector3.Zero;
    public Vector3 AngularVelocity { get; set; } = Vector3.Zero;
    public float Mass { get; set; } = 1.0f;
    public float Drag { get; set; } = 0.01f;
    public float AngularDrag { get; set; } = 0.05f;
    public bool UseGravity { get; set; } = true;
    public bool IsKinematic { get; set; } = false;
    
    public Vector3 Gravity { get; set; } = new Vector3(0, -9.81f, 0);
    
    public override void Update(GameTime gameTime)
    {
        if (IsKinematic)
            return;
        
        float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
        
        // Apply gravity
        if (UseGravity)
        {
            Velocity += Gravity * deltaTime;
        }
        
        // Apply drag
        Velocity *= (1.0f - Drag);
        AngularVelocity *= (1.0f - AngularDrag);
        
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
    /// Apply a force to the rigidbody
    /// </summary>
    public void AddForce(Vector3 force)
    {
        Velocity += force / Mass;
    }
    
    /// <summary>
    /// Apply an impulse to the rigidbody
    /// </summary>
    public void AddImpulse(Vector3 impulse)
    {
        Velocity += impulse / Mass;
    }
    
    /// <summary>
    /// Apply torque to the rigidbody
    /// </summary>
    public void AddTorque(Vector3 torque)
    {
        AngularVelocity += torque / Mass;
    }
}

/// <summary>
/// Simple physics manager for collision detection
/// </summary>
public class PhysicsWorld
{
    private List<Collider> _colliders = new List<Collider>();
    
    public void RegisterCollider(Collider collider)
    {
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
    /// Check for collisions between all registered colliders
    /// </summary>
    public void CheckCollisions()
    {
        for (int i = 0; i < _colliders.Count; i++)
        {
            for (int j = i + 1; j < _colliders.Count; j++)
            {
                if (_colliders[i].Intersects(_colliders[j]))
                {
                    // Handle collision
                    OnCollision(_colliders[i], _colliders[j]);
                }
            }
        }
    }
    
    private void OnCollision(Collider a, Collider b)
    {
        // This is where you would trigger collision events
        // For now, we'll just leave it as a placeholder
    }
    
    /// <summary>
    /// Raycast against all colliders
    /// </summary>
    public bool Raycast(Ray ray, out RaycastHit hit, float maxDistance = float.MaxValue)
    {
        hit = new RaycastHit();
        float closestDistance = maxDistance;
        bool foundHit = false;
        
        foreach (var collider in _colliders)
        {
            float? distance = ray.Intersects(collider.GetBoundingBox());
            
            if (distance.HasValue && distance.Value < closestDistance)
            {
                closestDistance = distance.Value;
                hit.Distance = distance.Value;
                hit.Point = ray.Position + ray.Direction * distance.Value;
                hit.Collider = collider;
                foundHit = true;
            }
        }
        
        return foundHit;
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
