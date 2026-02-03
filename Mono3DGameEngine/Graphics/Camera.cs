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
    private bool _viewDirty = true;
    private bool _projectionDirty = true;
    
    public static Camera Main { get; set; }
    
    public float FieldOfView
    {
        get => _fieldOfView;
        set
        {
            _fieldOfView = value;
            _projectionDirty = true;
        }
    }
    
    public float NearPlane
    {
        get => _nearPlane;
        set
        {
            _nearPlane = value;
            _projectionDirty = true;
        }
    }
    
    public float FarPlane
    {
        get => _farPlane;
        set
        {
            _farPlane = value;
            _projectionDirty = true;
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
            if (_projectionDirty)
            {
                UpdateProjectionMatrix();
            }
            return _projectionMatrix;
        }
    }
    
    public override void Initialize()
    {
        if (Main == null)
        {
            Main = this;
        }
        
        UpdateViewMatrix();
        UpdateProjectionMatrix();
    }
    
    public override void Update(GameTime gameTime)
    {
        _viewDirty = true; // Always update view matrix as transform may have changed
    }
    
    private void UpdateViewMatrix()
    {
        Vector3 position = Transform.Position;
        Vector3 target = position + Transform.Forward;
        Vector3 up = Transform.Up;
        
        _viewMatrix = Matrix.CreateLookAt(position, target, up);
        _viewDirty = false;
    }
    
    private void UpdateProjectionMatrix()
    {
        _projectionMatrix = Matrix.CreatePerspectiveFieldOfView(
            _fieldOfView,
            Screen.AspectRatio,
            _nearPlane,
            _farPlane
        );
        _projectionDirty = false;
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
}
