using Microsoft.Xna.Framework;

namespace Mono3DGameEngine.Graphics;

/// <summary>
/// Base class for all lights
/// </summary>
public abstract class Light : Scene.Component
{
    public Color Color { get; set; } = Color.White;
    public float Intensity { get; set; } = 1.0f;
    public bool CastShadows { get; set; } = false;
}

/// <summary>
/// Directional light (like the sun)
/// </summary>
public class DirectionalLight : Light
{
    public Vector3 Direction
    {
        get => Transform.Forward;
        set => Transform.LookAt(Transform.Position + value, Vector3.Up);
    }
    
    public DirectionalLight()
    {
        Color = Color.White;
        Intensity = 1.0f;
    }
}

/// <summary>
/// Point light (emits in all directions)
/// </summary>
public class PointLight : Light
{
    public float Range { get; set; } = 10.0f;
    public float Attenuation { get; set; } = 1.0f;
    
    public PointLight()
    {
        Color = Color.White;
        Intensity = 1.0f;
    }
    
    /// <summary>
    /// Calculate light intensity at a distance
    /// </summary>
    public float GetIntensityAtDistance(float distance)
    {
        if (distance > Range)
            return 0;
        
        return Intensity / (1.0f + Attenuation * distance * distance);
    }
}

/// <summary>
/// Spot light (cone-shaped light)
/// </summary>
public class SpotLight : Light
{
    public float Range { get; set; } = 10.0f;
    public float SpotAngle { get; set; } = 45.0f;
    public float Attenuation { get; set; } = 1.0f;
    
    public Vector3 Direction
    {
        get => Transform.Forward;
        set => Transform.LookAt(Transform.Position + value, Vector3.Up);
    }
    
    public SpotLight()
    {
        Color = Color.White;
        Intensity = 1.0f;
    }
    
    /// <summary>
    /// Check if a point is within the spotlight cone
    /// </summary>
    public bool IsPointInCone(Vector3 point)
    {
        Vector3 lightToPoint = point - Transform.Position;
        float distance = lightToPoint.Length();
        
        if (distance > Range)
            return false;
        
        lightToPoint.Normalize();
        float angle = (float)System.Math.Acos(Vector3.Dot(lightToPoint, Direction));
        
        return angle <= MathHelper.ToRadians(SpotAngle / 2);
    }
}

/// <summary>
/// Ambient light (uniform lighting)
/// </summary>
public class AmbientLight : Light
{
    public AmbientLight()
    {
        Color = new Color(50, 50, 50);
        Intensity = 1.0f;
    }
}
