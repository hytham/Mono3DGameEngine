using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Mono3DGameEngine.Core;

/// <summary>
/// Centralized input management for keyboard, mouse, and gamepad
/// </summary>
public static class Input
{
    private static KeyboardState _currentKeyState;
    private static KeyboardState _previousKeyState;
    
    private static MouseState _currentMouseState;
    private static MouseState _previousMouseState;
    
    private static GamePadState _currentGamePadState;
    private static GamePadState _previousGamePadState;
    
    /// <summary>
    /// Current mouse position in screen coordinates
    /// </summary>
    public static Vector2 MousePosition => new Vector2(_currentMouseState.X, _currentMouseState.Y);
    
    /// <summary>
    /// Mouse movement delta since last frame
    /// </summary>
    public static Vector2 MouseDelta => new Vector2(
        _currentMouseState.X - _previousMouseState.X,
        _currentMouseState.Y - _previousMouseState.Y
    );
    
    /// <summary>
    /// Mouse scroll wheel delta
    /// </summary>
    public static int ScrollWheelDelta => _currentMouseState.ScrollWheelValue - _previousMouseState.ScrollWheelValue;
    
    internal static void Update()
    {
        _previousKeyState = _currentKeyState;
        _currentKeyState = Keyboard.GetState();
        
        _previousMouseState = _currentMouseState;
        _currentMouseState = Mouse.GetState();
        
        _previousGamePadState = _currentGamePadState;
        _currentGamePadState = GamePad.GetState(PlayerIndex.One);
    }
    
    // Keyboard Methods
    public static bool IsKeyDown(Keys key) => _currentKeyState.IsKeyDown(key);
    public static bool IsKeyUp(Keys key) => _currentKeyState.IsKeyUp(key);
    public static bool IsKeyPressed(Keys key) => _currentKeyState.IsKeyDown(key) && _previousKeyState.IsKeyUp(key);
    public static bool IsKeyReleased(Keys key) => _currentKeyState.IsKeyUp(key) && _previousKeyState.IsKeyDown(key);
    
    // Mouse Button Methods
    public static bool IsLeftMouseDown() => _currentMouseState.LeftButton == ButtonState.Pressed;
    public static bool IsLeftMousePressed() => 
        _currentMouseState.LeftButton == ButtonState.Pressed && 
        _previousMouseState.LeftButton == ButtonState.Released;
    public static bool IsLeftMouseReleased() => 
        _currentMouseState.LeftButton == ButtonState.Released && 
        _previousMouseState.LeftButton == ButtonState.Pressed;
    
    public static bool IsRightMouseDown() => _currentMouseState.RightButton == ButtonState.Pressed;
    public static bool IsRightMousePressed() => 
        _currentMouseState.RightButton == ButtonState.Pressed && 
        _previousMouseState.RightButton == ButtonState.Released;
    public static bool IsRightMouseReleased() => 
        _currentMouseState.RightButton == ButtonState.Released && 
        _previousMouseState.RightButton == ButtonState.Pressed;
    
    public static bool IsMiddleMouseDown() => _currentMouseState.MiddleButton == ButtonState.Pressed;
    
    // GamePad Methods
    public static bool IsButtonDown(Buttons button) => _currentGamePadState.IsButtonDown(button);
    public static bool IsButtonPressed(Buttons button) => 
        _currentGamePadState.IsButtonDown(button) && 
        _previousGamePadState.IsButtonUp(button);
    public static bool IsButtonReleased(Buttons button) => 
        _currentGamePadState.IsButtonUp(button) && 
        _previousGamePadState.IsButtonDown(button);
    
    public static Vector2 LeftThumbStick => _currentGamePadState.ThumbSticks.Left;
    public static Vector2 RightThumbStick => _currentGamePadState.ThumbSticks.Right;
    public static float LeftTrigger => _currentGamePadState.Triggers.Left;
    public static float RightTrigger => _currentGamePadState.Triggers.Right;
}
