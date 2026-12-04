using Microsoft.Xna.Framework;

namespace Mono3DGameEngine.Scene;

/// <summary>
/// A component whose draw submission is ordered by the scene render queue.
/// </summary>
public interface IRenderQueueComponent
{
    bool IsTransparent { get; }
    Vector3 RenderSortPosition { get; }
}
