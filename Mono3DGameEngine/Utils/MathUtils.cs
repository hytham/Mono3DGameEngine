using System;
using Microsoft.Xna.Framework;

namespace Mono3DGameEngine.Utils;

/// <summary>
/// Math utility functions
/// </summary>
public static class MathUtils
{
    /// <summary>
    /// Linearly interpolate between two values
    /// </summary>
    public static float Lerp(float a, float b, float t)
    {
        return a + (b - a) * MathHelper.Clamp(t, 0, 1);
    }
    
    /// <summary>
    /// Linearly interpolate between two vectors
    /// </summary>
    public static Vector3 Lerp(Vector3 a, Vector3 b, float t)
    {
        return Vector3.Lerp(a, b, MathHelper.Clamp(t, 0, 1));
    }
    
    /// <summary>
    /// Smooth interpolation using cosine
    /// </summary>
    public static float SmoothStep(float a, float b, float t)
    {
        t = MathHelper.Clamp(t, 0, 1);
        t = t * t * (3 - 2 * t);
        return a + (b - a) * t;
    }
    
    /// <summary>
    /// Move current value towards target at a maximum rate
    /// </summary>
    public static float MoveTowards(float current, float target, float maxDelta)
    {
        if (Math.Abs(target - current) <= maxDelta)
            return target;
        
        return current + Math.Sign(target - current) * maxDelta;
    }
    
    /// <summary>
    /// Move current vector towards target at a maximum rate
    /// </summary>
    public static Vector3 MoveTowards(Vector3 current, Vector3 target, float maxDistanceDelta)
    {
        Vector3 direction = target - current;
        float distance = direction.Length();
        
        if (distance <= maxDistanceDelta || distance == 0)
            return target;
        
        return current + direction / distance * maxDistanceDelta;
    }
    
    /// <summary>
    /// Clamp a value between min and max
    /// </summary>
    public static float Clamp(float value, float min, float max)
    {
        return MathHelper.Clamp(value, min, max);
    }
    
    /// <summary>
    /// Clamp a vector between min and max vectors
    /// </summary>
    public static Vector3 Clamp(Vector3 value, Vector3 min, Vector3 max)
    {
        return new Vector3(
            MathHelper.Clamp(value.X, min.X, max.X),
            MathHelper.Clamp(value.Y, min.Y, max.Y),
            MathHelper.Clamp(value.Z, min.Z, max.Z)
        );
    }
    
    /// <summary>
    /// Wrap value between 0 and max
    /// </summary>
    public static float Repeat(float value, float max)
    {
        return value - (float)Math.Floor(value / max) * max;
    }
    
    /// <summary>
    /// Ping-pong between 0 and max
    /// </summary>
    public static float PingPong(float value, float max)
    {
        value = Repeat(value, max * 2);
        return max - Math.Abs(value - max);
    }
    
    /// <summary>
    /// Convert degrees to radians
    /// </summary>
    public static float ToRadians(float degrees)
    {
        return MathHelper.ToRadians(degrees);
    }
    
    /// <summary>
    /// Convert radians to degrees
    /// </summary>
    public static float ToDegrees(float radians)
    {
        return MathHelper.ToDegrees(radians);
    }
    
    /// <summary>
    /// Calculate distance between two points
    /// </summary>
    public static float Distance(Vector3 a, Vector3 b)
    {
        return Vector3.Distance(a, b);
    }
    
    /// <summary>
    /// Calculate squared distance (faster than Distance)
    /// </summary>
    public static float DistanceSquared(Vector3 a, Vector3 b)
    {
        return Vector3.DistanceSquared(a, b);
    }
}
