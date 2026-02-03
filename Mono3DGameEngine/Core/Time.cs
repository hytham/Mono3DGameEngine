using Microsoft.Xna.Framework;

namespace Mono3DGameEngine.Core;

/// <summary>
/// Provides time-related functionality for the game engine
/// </summary>
public static class Time
{
    /// <summary>
    /// Time elapsed since the last frame in seconds
    /// </summary>
    public static float DeltaTime { get; private set; }
    
    /// <summary>
    /// Total elapsed game time in seconds
    /// </summary>
    public static float TotalTime { get; private set; }
    
    /// <summary>
    /// Current frames per second
    /// </summary>
    public static int FPS { get; private set; }
    
    /// <summary>
    /// Time scale for slow motion or fast forward effects (1.0 = normal speed)
    /// </summary>
    public static float TimeScale { get; set; } = 1.0f;
    
    private static int _frameCount;
    private static float _fpsTimer;
    
    internal static void Update(GameTime gameTime)
    {
        DeltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds * TimeScale;
        TotalTime = (float)gameTime.TotalGameTime.TotalSeconds;
        
        // Update FPS counter
        _frameCount++;
        _fpsTimer += (float)gameTime.ElapsedGameTime.TotalSeconds;
        
        if (_fpsTimer >= 1.0f)
        {
            FPS = _frameCount;
            _frameCount = 0;
            _fpsTimer -= 1.0f;
        }
    }
}
