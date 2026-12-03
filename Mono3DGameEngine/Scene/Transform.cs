using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace Mono3DGameEngine.Scene;

/// <summary>
/// Handles position, rotation, and scale of GameObjects
/// </summary>
public class Transform
{
    private GameObject _gameObject;
    private Vector3 _position = Vector3.Zero;
    private Quaternion _rotation = Quaternion.Identity;
    private Vector3 _scale = Vector3.One;
    private Matrix _worldMatrix = Matrix.Identity;
    private bool _isDirty = true;
    private readonly List<Transform> _children = new List<Transform>();
    
    public Transform Parent { get; private set; }
    public GameObject GameObject => _gameObject;
    
    public Vector3 Position
    {
        get => _position;
        set
        {
            _position = value;
            MarkDirty();
        }
    }
    
    public Quaternion Rotation
    {
        get => _rotation;
        set
        {
            _rotation = value;
            MarkDirty();
        }
    }
    
    public Vector3 Scale
    {
        get => _scale;
        set
        {
            _scale = value;
            MarkDirty();
        }
    }
    
    public Vector3 EulerAngles
    {
        get
        {
            // Convert quaternion to euler angles
            Vector3 angles;
            
            // Roll (x-axis rotation)
            double sinr_cosp = 2 * (_rotation.W * _rotation.X + _rotation.Y * _rotation.Z);
            double cosr_cosp = 1 - 2 * (_rotation.X * _rotation.X + _rotation.Y * _rotation.Y);
            angles.X = (float)Math.Atan2(sinr_cosp, cosr_cosp);
            
            // Pitch (y-axis rotation)
            double sinp = 2 * (_rotation.W * _rotation.Y - _rotation.Z * _rotation.X);
            if (Math.Abs(sinp) >= 1)
                angles.Y = (float)Math.CopySign(Math.PI / 2, sinp);
            else
                angles.Y = (float)Math.Asin(sinp);
            
            // Yaw (z-axis rotation)
            double siny_cosp = 2 * (_rotation.W * _rotation.Z + _rotation.X * _rotation.Y);
            double cosy_cosp = 1 - 2 * (_rotation.Y * _rotation.Y + _rotation.Z * _rotation.Z);
            angles.Z = (float)Math.Atan2(siny_cosp, cosy_cosp);
            
            return angles;
        }
        set
        {
            _rotation = Quaternion.CreateFromYawPitchRoll(value.Y, value.X, value.Z);
            MarkDirty();
        }
    }
    
    public Vector3 Forward => Vector3.Transform(Vector3.Forward, _rotation);
    public Vector3 Right => Vector3.Transform(Vector3.Right, _rotation);
    public Vector3 Up => Vector3.Transform(Vector3.Up, _rotation);
    
    public Matrix WorldMatrix
    {
        get
        {
            if (_isDirty)
            {
                UpdateWorldMatrix();
            }
            return _worldMatrix;
        }
    }
    
    public Transform(GameObject gameObject)
    {
        _gameObject = gameObject;
    }

    private void MarkDirty()
    {
        _isDirty = true;
        foreach (Transform child in _children)
            child.MarkDirty();
    }
    
    private void UpdateWorldMatrix()
    {
        _worldMatrix = Matrix.CreateScale(_scale) * 
                      Matrix.CreateFromQuaternion(_rotation) * 
                      Matrix.CreateTranslation(_position);
        
        if (Parent != null)
        {
            _worldMatrix *= Parent.WorldMatrix;
        }
        
        _isDirty = false;
    }
    
    /// <summary>
    /// Translate the transform by a vector
    /// </summary>
    public void Translate(Vector3 translation, Space relativeTo = Space.World)
    {
        if (relativeTo == Space.World)
        {
            Position += translation;
        }
        else
        {
            Position += Vector3.Transform(translation, _rotation);
        }
    }
    
    /// <summary>
    /// Rotate the transform by euler angles
    /// </summary>
    public void Rotate(Vector3 eulerAngles, Space relativeTo = Space.World)
    {
        Quaternion rotation = Quaternion.CreateFromYawPitchRoll(
            MathHelper.ToRadians(eulerAngles.Y),
            MathHelper.ToRadians(eulerAngles.X),
            MathHelper.ToRadians(eulerAngles.Z)
        );
        
        if (relativeTo == Space.World)
        {
            _rotation = rotation * _rotation;
        }
        else
        {
            _rotation *= rotation;
        }
        
        MarkDirty();
    }
    
    /// <summary>
    /// Rotate around an axis
    /// </summary>
    public void RotateAround(Vector3 point, Vector3 axis, float angle)
    {
        Vector3 direction = _position - point;
        direction = Vector3.Transform(direction, Quaternion.CreateFromAxisAngle(axis, angle));
        _position = point + direction;
        
        _rotation *= Quaternion.CreateFromAxisAngle(axis, angle);
        MarkDirty();
    }
    
    /// <summary>
    /// Make the transform look at a target position
    /// </summary>
    public void LookAt(Vector3 target, Vector3 up)
    {
        Vector3 forward = Vector3.Normalize(target - _position);
        _rotation = Quaternion.CreateFromRotationMatrix(
            Matrix.CreateWorld(_position, forward, up)
        );
        MarkDirty();
    }
    
    /// <summary>
    /// Set the parent transform
    /// </summary>
    public void SetParent(Transform parent)
    {
        if (ReferenceEquals(parent, this))
            throw new InvalidOperationException("A transform cannot be its own parent.");

        for (Transform ancestor = parent; ancestor != null; ancestor = ancestor.Parent)
        {
            if (ReferenceEquals(ancestor, this))
                throw new InvalidOperationException("A transform cannot be parented to one of its descendants.");
        }

        if (ReferenceEquals(Parent, parent))
            return;

        Parent?._children.Remove(this);
        Parent = parent;
        Parent?._children.Add(this);
        MarkDirty();
    }
}

public enum Space
{
    World,
    Local
}
