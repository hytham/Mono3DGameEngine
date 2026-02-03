using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Mono3DGameEngine.Core;

namespace Mono3DGameEngine.Utils;

/// <summary>
/// Debug drawing utilities for development
/// </summary>
public static class DebugDraw
{
    private static SpriteBatch _spriteBatch;
    private static SpriteFont _font;
    private static Texture2D _pixel;
    private static GraphicsDevice _graphicsDevice;
    
    /// <summary>
    /// Initialize debug drawing system
    /// </summary>
    public static void Initialize(GraphicsDevice graphicsDevice)
    {
        _graphicsDevice = graphicsDevice;
        _pixel = new Texture2D(graphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
        _spriteBatch = new SpriteBatch(graphicsDevice);
    }
    
    /// <summary>
    /// Set the font for text drawing
    /// </summary>
    public static void SetFont(SpriteFont font)
    {
        _font = font;
    }
    
    /// <summary>
    /// Begin drawing debug shapes
    /// </summary>
    public static void Begin()
    {
        _spriteBatch?.Begin();
    }
    
    /// <summary>
    /// End drawing debug shapes
    /// </summary>
    public static void End()
    {
        _spriteBatch?.End();
    }
    
    /// <summary>
    /// Draw a line on screen
    /// </summary>
    public static void DrawLine(Vector2 start, Vector2 end, Color color, float thickness = 1f)
    {
        if (_spriteBatch == null || _pixel == null)
            return;
        
        float distance = Vector2.Distance(start, end);
        float angle = (float)Math.Atan2(end.Y - start.Y, end.X - start.X);
        
        _spriteBatch.Draw(_pixel, start, null, color, angle, Vector2.Zero, 
            new Vector2(distance, thickness), SpriteEffects.None, 0);
    }
    
    /// <summary>
    /// Draw a rectangle on screen
    /// </summary>
    public static void DrawRectangle(Rectangle rect, Color color, float thickness = 1f)
    {
        if (_spriteBatch == null || _pixel == null)
            return;
        
        // Top
        _spriteBatch.Draw(_pixel, new Rectangle(rect.X, rect.Y, rect.Width, (int)thickness), color);
        // Bottom
        _spriteBatch.Draw(_pixel, new Rectangle(rect.X, rect.Bottom - (int)thickness, rect.Width, (int)thickness), color);
        // Left
        _spriteBatch.Draw(_pixel, new Rectangle(rect.X, rect.Y, (int)thickness, rect.Height), color);
        // Right
        _spriteBatch.Draw(_pixel, new Rectangle(rect.Right - (int)thickness, rect.Y, (int)thickness, rect.Height), color);
    }
    
    /// <summary>
    /// Draw filled rectangle on screen
    /// </summary>
    public static void DrawFilledRectangle(Rectangle rect, Color color)
    {
        if (_spriteBatch == null || _pixel == null)
            return;
        
        _spriteBatch.Draw(_pixel, rect, color);
    }
    
    /// <summary>
    /// Draw text on screen
    /// </summary>
    public static void DrawText(string text, Vector2 position, Color color)
    {
        if (_spriteBatch == null || _font == null)
            return;
        
        _spriteBatch.DrawString(_font, text, position, color);
    }
    
    /// <summary>
    /// Draw FPS counter
    /// </summary>
    public static void DrawFPS(Vector2 position)
    {
        DrawText($"FPS: {Time.FPS}", position, Color.Yellow);
    }
}
