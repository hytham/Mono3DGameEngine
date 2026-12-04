using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Mono3DGameEngine.Graphics;

/// <summary>
/// CPU-side bounds utilities for renderer visibility checks.
/// </summary>
public static class RenderCulling
{
    /// <summary>
    /// Transforms a local-space sphere into a conservative world-space sphere.
    /// </summary>
    public static BoundingSphere TransformBounds(BoundingSphere localBounds, Matrix world)
    {
        if (!float.IsFinite(localBounds.Radius) || localBounds.Radius < 0f)
            throw new ArgumentOutOfRangeException(nameof(localBounds), "The bounds radius must be finite and non-negative.");

        float maximumRowSum = Math.Max(
            Math.Max(Math.Abs(world.M11) + Math.Abs(world.M12) + Math.Abs(world.M13),
                Math.Abs(world.M21) + Math.Abs(world.M22) + Math.Abs(world.M23)),
            Math.Abs(world.M31) + Math.Abs(world.M32) + Math.Abs(world.M33));
        float maximumColumnSum = Math.Max(
            Math.Max(Math.Abs(world.M11) + Math.Abs(world.M21) + Math.Abs(world.M31),
                Math.Abs(world.M12) + Math.Abs(world.M22) + Math.Abs(world.M32)),
            Math.Abs(world.M13) + Math.Abs(world.M23) + Math.Abs(world.M33));
        float maximumScale = (float)Math.Sqrt(maximumRowSum * maximumColumnSum);

        return new BoundingSphere(
            Vector3.Transform(localBounds.Center, world),
            localBounds.Radius * maximumScale);
    }

    /// <summary>
    /// Returns whether transformed local bounds intersect the camera frustum.
    /// </summary>
    public static bool IsVisible(BoundingSphere localBounds, Matrix world, BoundingFrustum frustum)
    {
        if (frustum == null)
            throw new ArgumentNullException(nameof(frustum));

        return frustum.Contains(TransformBounds(localBounds, world)) != ContainmentType.Disjoint;
    }
}
