using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Mono3DGameEngine.Core;

namespace Mono3DGameEngine.Graphics;

/// <summary>
/// Camera component for 3D rendering
/// </summary>
public class Camera : Scene.Component
{
    private float _fieldOfView = MathHelper.PiOver4;
    private float _nearPlane = 0.1f;
    private float _farPlane = 1000f;
    private Matrix _viewMatrix;
    private Matrix _projectionMatrix;
    private BoundingFrustum _viewFrustum;
    private bool _viewDirty = true;
    private bool _projectionDirty = true;
    private bool _frustumDirty = true;
    private float _lastAspectRatio = float.NaN;

    public static Camera Main { get; set; }
    
    public float FieldOfView
    {
        get => _fieldOfView;
        set
        {
            if (!float.IsFinite(value) || value <= 0f || value >= MathHelper.Pi)
                throw new ArgumentOutOfRangeException(nameof(value), "Field of view must be finite and between 0 and PI radians.");

            _fieldOfView = value;
            _projectionDirty = true;
            _frustumDirty = true;
        }
    }
    
    public float NearPlane
    {
        get => _nearPlane;
        set
        {
            if (!float.IsFinite(value) || value <= 0f || value >= FarPlane)
                throw new ArgumentOutOfRangeException(nameof(value), "Near plane must be finite, positive, and less than the far plane.");

            _nearPlane = value;
            _projectionDirty = true;
            _frustumDirty = true;
        }
    }
    
    public float FarPlane
    {
        get => _farPlane;
        set
        {
            if (!float.IsFinite(value) || value <= NearPlane)
                throw new ArgumentOutOfRangeException(nameof(value), "Far plane must be finite and greater than the near plane.");

            _farPlane = value;
            _projectionDirty = true;
            _frustumDirty = true;
        }
    }
    
    public Matrix ViewMatrix
    {
        get
        {
            if (_viewDirty)
            {
                UpdateViewMatrix();
            }
            return _viewMatrix;
        }
    }
    
    public Matrix ProjectionMatrix
    {
        get
        {
            float aspectRatio = GetAspectRatio();
            if (_projectionDirty || aspectRatio != _lastAspectRatio)
                UpdateProjectionMatrix(aspectRatio);
            return _projectionMatrix;
        }
    }

    /// <summary>
    /// Cached world-space visibility frustum matching the current view and projection matrices.
    /// </summary>
    public BoundingFrustum ViewFrustum
    {
        get
        {
            Matrix view = ViewMatrix;
            Matrix projection = ProjectionMatrix;
            if (_frustumDirty)
            {
                _viewFrustum = new BoundingFrustum(view * projection);
                _frustumDirty = false;
            }

            return _viewFrustum;
        }
    }

    public override void Initialize()
    {
        if (Main == null)
        {
            Main = this;
        }
        
        UpdateViewMatrix();
        UpdateProjectionMatrix(GetAspectRatio());
    }
    
    public override void Update(GameTime gameTime)
    {
        _viewDirty = true; // Always update view matrix as transform may have changed
        _frustumDirty = true;
    }
    
    private void UpdateViewMatrix()
    {
        Vector3 position = Transform.Position;
        Vector3 target = position + Transform.Forward;
        Vector3 up = Transform.Up;
        
        _viewMatrix = Matrix.CreateLookAt(position, target, up);
        _viewDirty = false;
        _frustumDirty = true;
    }
    
    private float GetAspectRatio()
    {
        GraphicsDevice graphicsDevice = EngineServices.GraphicsDevice;
        if (graphicsDevice != null && graphicsDevice.Viewport.Width > 0 && graphicsDevice.Viewport.Height > 0)
            return (float)graphicsDevice.Viewport.Width / graphicsDevice.Viewport.Height;

        return Screen.Width > 0 && Screen.Height > 0 ? Screen.AspectRatio : 1f;
    }

    private void UpdateProjectionMatrix(float aspectRatio)
    {
        _projectionMatrix = Matrix.CreatePerspectiveFieldOfView(
            _fieldOfView,
            aspectRatio,
            _nearPlane,
            _farPlane
        );
        _lastAspectRatio = aspectRatio;
        _projectionDirty = false;
        _frustumDirty = true;
    }
    
    /// <summary>
    /// Convert screen point to ray in world space
    /// </summary>
    public Ray ScreenPointToRay(Vector2 screenPoint)
    {
        Vector3 nearPoint = Screen.Width > 0 ? 
            ScreenToWorld(new Vector3(screenPoint, 0)) : 
            Vector3.Zero;
        Vector3 farPoint = Screen.Width > 0 ? 
            ScreenToWorld(new Vector3(screenPoint, 1)) : 
            Vector3.Forward;
        
        Vector3 direction = Vector3.Normalize(farPoint - nearPoint);
        return new Ray(nearPoint, direction);
    }
    
    /// <summary>
    /// Convert screen coordinates to world coordinates
    /// </summary>
    public Vector3 ScreenToWorld(Vector3 screenPoint)
    {
        Viewport viewport = new Viewport(0, 0, Screen.Width, Screen.Height);
        return viewport.Unproject(screenPoint, ProjectionMatrix, ViewMatrix, Matrix.Identity);
    }
    
    /// <summary>
    /// Convert world coordinates to screen coordinates
    /// </summary>
    public Vector3 WorldToScreen(Vector3 worldPoint)
    {
        Viewport viewport = new Viewport(0, 0, Screen.Width, Screen.Height);
        return viewport.Project(worldPoint, ProjectionMatrix, ViewMatrix, Matrix.Identity);
    }

    public override void Destroy()
    {
        if (ReferenceEquals(Main, this))
            Main = null;
    }
}
