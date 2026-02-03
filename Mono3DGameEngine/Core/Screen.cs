using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Mono3DGameEngine.Core;

/// <summary>
/// Screen and display information
/// </summary>
public static class Screen
{
    private static GraphicsDeviceManager _graphics;
    private static GraphicsDevice _graphicsDevice;
    
    public static int Width { get; private set; }
    public static int Height { get; private set; }
    public static float AspectRatio => (float)Width / Height;
    public static Vector2 Center => new Vector2(Width / 2f, Height / 2f);
    
    public static bool IsFullScreen
    {
        get => _graphics?.IsFullScreen ?? false;
        set
        {
            if (_graphics != null)
            {
                _graphics.IsFullScreen = value;
                _graphics.ApplyChanges();
            }
        }
    }
    
    public static bool VSync
    {
        get => _graphics?.SynchronizeWithVerticalRetrace ?? false;
        set
        {
            if (_graphics != null)
            {
                _graphics.SynchronizeWithVerticalRetrace = value;
                _graphics.ApplyChanges();
            }
        }
    }
    
    internal static void Initialize(GraphicsDeviceManager graphics, GraphicsDevice graphicsDevice)
    {
        _graphics = graphics;
        _graphicsDevice = graphicsDevice;
        UpdateDimensions();
    }
    
    internal static void UpdateDimensions()
    {
        if (_graphicsDevice != null)
        {
            Width = _graphicsDevice.Viewport.Width;
            Height = _graphicsDevice.Viewport.Height;
        }
    }
    
    public static void SetResolution(int width, int height)
    {
        if (_graphics != null)
        {
            _graphics.PreferredBackBufferWidth = width;
            _graphics.PreferredBackBufferHeight = height;
            _graphics.ApplyChanges();
            UpdateDimensions();
        }
    }
    
    public static Vector2 ScreenToNormalized(Vector2 screenPos)
    {
        return new Vector2(screenPos.X / Width, screenPos.Y / Height);
    }
    
    public static Vector2 NormalizedToScreen(Vector2 normalizedPos)
    {
        return new Vector2(normalizedPos.X * Width, normalizedPos.Y * Height);
    }
}
