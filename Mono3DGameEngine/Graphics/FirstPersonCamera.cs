using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Mono3DGameEngine.Core;

namespace Mono3DGameEngine.Graphics;

/// <summary>
/// First-person camera controller
/// </summary>
public class FirstPersonCamera : Scene.Component
{
    private Camera _camera;
    private float _moveSpeed = 5.0f;
    private float _lookSpeed = 0.002f;
    private float _yaw = 0;
    private float _pitch = 0;
    
    public float MoveSpeed { get => _moveSpeed; set => _moveSpeed = value; }
    public float LookSpeed { get => _lookSpeed; set => _lookSpeed = value; }
    
    public override void Initialize()
    {
        _camera = GameObject.GetComponent<Camera>();
        if (_camera == null)
        {
            _camera = GameObject.AddComponent<Camera>();
        }
    }
    
    public override void Update(GameTime gameTime)
    {
        float deltaTime = Time.DeltaTime;
        
        // Mouse look
        if (Input.IsRightMouseDown())
        {
            Vector2 mouseDelta = Input.MouseDelta;
            _yaw -= mouseDelta.X * _lookSpeed;
            _pitch -= mouseDelta.Y * _lookSpeed;
            
            // Clamp pitch to avoid gimbal lock
            _pitch = MathHelper.Clamp(_pitch, -MathHelper.PiOver2 + 0.1f, MathHelper.PiOver2 - 0.1f);
            
            Transform.Rotation = Quaternion.CreateFromYawPitchRoll(_yaw, _pitch, 0);
        }
        
        // Movement
        Vector3 moveDirection = Vector3.Zero;
        
        if (Input.IsKeyDown(Keys.W))
            moveDirection += Transform.Forward;
        if (Input.IsKeyDown(Keys.S))
            moveDirection -= Transform.Forward;
        if (Input.IsKeyDown(Keys.A))
            moveDirection -= Transform.Right;
        if (Input.IsKeyDown(Keys.D))
            moveDirection += Transform.Right;
        if (Input.IsKeyDown(Keys.E) || Input.IsKeyDown(Keys.Space))
            moveDirection += Vector3.Up;
        if (Input.IsKeyDown(Keys.Q) || Input.IsKeyDown(Keys.LeftControl))
            moveDirection -= Vector3.Up;
        
        if (moveDirection != Vector3.Zero)
        {
            moveDirection.Normalize();
            Transform.Position += moveDirection * _moveSpeed * deltaTime;
        }
    }
}
