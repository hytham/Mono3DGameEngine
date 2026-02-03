using Microsoft.Xna.Framework.Graphics;

namespace Mono3DGameEngine.Graphics;

/// <summary>
/// Static service locator for engine services
/// </summary>
public static class EngineServices
{
    public static GraphicsDevice GraphicsDevice { get; internal set; }
}
