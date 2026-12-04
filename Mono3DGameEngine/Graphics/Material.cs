using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Mono3DGameEngine.Graphics;

/// <summary>
/// Material defines the visual appearance of a 3D object
/// </summary>
public class Material
{
    public string Name { get; set; }
    public Shader Shader { get; set; }
    
    // Base properties
    public Color DiffuseColor { get; set; } = Color.White;
    public Texture2D DiffuseTexture { get; set; }
    public Texture2D NormalMap { get; set; }
    public Texture2D SpecularMap { get; set; }
    public Texture2D EmissiveMap { get; set; }
    
    // Material properties
    public float Metallic { get; set; } = 0.0f;
    public float Roughness { get; set; } = 0.5f;
    public float Specular { get; set; } = 0.5f;
    public float SpecularPower { get; set; } = 32.0f;
    public float Emission { get; set; } = 0.0f;
    public Color EmissiveColor { get; set; } = Color.Black;
    public float Alpha { get; set; } = 1.0f;
    
    // Advanced properties
    public bool UseNormalMap { get; set; } = false;
    public bool UseSpecularMap { get; set; } = false;
    public bool UseEmissiveMap { get; set; } = false;
    public bool IsTransparent { get; set; } = false;
    public bool DoubleSided { get; set; } = false;
    
    // Texture tiling and offset
    public Vector2 TextureScale { get; set; } = Vector2.One;
    public Vector2 TextureOffset { get; set; } = Vector2.Zero;
    
    // Custom shader parameters
    private Dictionary<string, object> _customParameters = new Dictionary<string, object>();
    
    public Material(string name = "Default Material")
    {
        Name = name;
    }
    
    /// <summary>
    /// Set a custom shader parameter
    /// </summary>
    public void SetParameter(string name, object value)
    {
        _customParameters[name] = value;
    }
    
    /// <summary>
    /// Get a custom shader parameter
    /// </summary>
    public T GetParameter<T>(string name)
    {
        if (_customParameters.TryGetValue(name, out object value))
        {
            return (T)value;
        }
        return default(T);
    }
    
    /// <summary>
    /// Apply this material to an effect
    /// </summary>
    public void ApplyToEffect(Effect effect)
    {
        if (effect == null)
            throw new ArgumentNullException(nameof(effect));

        if (effect is BasicEffect basicEffect)
        {
            basicEffect.DiffuseColor = DiffuseColor.ToVector3();
            basicEffect.Alpha = Alpha;
            basicEffect.SpecularColor = Vector3.One * Specular;
            basicEffect.SpecularPower = SpecularPower;
            basicEffect.EmissiveColor = EmissiveColor.ToVector3() * Emission;
            basicEffect.Texture = DiffuseTexture;
            basicEffect.TextureEnabled = DiffuseTexture != null;
        }
        else
        {
            Shader.SetEffectParameter(effect, "DiffuseColor", DiffuseColor.ToVector3());
            Shader.SetEffectParameter(effect, "BaseColor", DiffuseColor.ToVector4());
            Shader.SetEffectParameter(effect, "Alpha", Alpha);
            Shader.SetEffectParameter(effect, "Metallic", Metallic);
            Shader.SetEffectParameter(effect, "Roughness", Roughness);
            Shader.SetEffectParameter(effect, "Specular", Specular);
            Shader.SetEffectParameter(effect, "SpecularPower", SpecularPower);
            Shader.SetEffectParameter(effect, "Emission", Emission);
            Shader.SetEffectParameter(effect, "EmissiveColor", EmissiveColor.ToVector3());
            Shader.SetEffectTextureParameter(effect, "DiffuseTexture", DiffuseTexture);
            Shader.SetEffectTextureParameter(effect, "Texture", DiffuseTexture);
            Shader.SetEffectTextureParameter(effect, "NormalMap", NormalMap);
            Shader.SetEffectTextureParameter(effect, "SpecularMap", SpecularMap);
            Shader.SetEffectTextureParameter(effect, "EmissiveMap", EmissiveMap);
            Shader.SetEffectParameter(effect, "HasDiffuseTexture", DiffuseTexture != null);
            Shader.SetEffectParameter(effect, "HasNormalMap", UseNormalMap && NormalMap != null);
            Shader.SetEffectParameter(effect, "HasSpecularMap", UseSpecularMap && SpecularMap != null);
            Shader.SetEffectParameter(effect, "HasEmissiveMap", UseEmissiveMap && EmissiveMap != null);
            Shader.SetEffectParameter(effect, "UseNormalMap", UseNormalMap);
            Shader.SetEffectParameter(effect, "UseSpecularMap", UseSpecularMap);
            Shader.SetEffectParameter(effect, "UseEmissiveMap", UseEmissiveMap);
            Shader.SetEffectParameter(effect, "TextureScale", TextureScale);
            Shader.SetEffectParameter(effect, "TextureOffset", TextureOffset);
        }

        Shader?.ApplyTo(effect);
        foreach (KeyValuePair<string, object> parameter in _customParameters)
            Shader.SetEffectParameter(effect, parameter.Key, parameter.Value);
    }

    /// <summary>
    /// Clone this material
    /// </summary>
    public Material Clone()
    {
        Material clone = new Material(Name + " (Clone)");
        clone.Shader = Shader;
        clone.DiffuseColor = DiffuseColor;
        clone.DiffuseTexture = DiffuseTexture;
        clone.NormalMap = NormalMap;
        clone.SpecularMap = SpecularMap;
        clone.EmissiveMap = EmissiveMap;
        clone.Metallic = Metallic;
        clone.Roughness = Roughness;
        clone.Specular = Specular;
        clone.SpecularPower = SpecularPower;
        clone.Emission = Emission;
        clone.EmissiveColor = EmissiveColor;
        clone.Alpha = Alpha;
        clone.UseNormalMap = UseNormalMap;
        clone.UseSpecularMap = UseSpecularMap;
        clone.UseEmissiveMap = UseEmissiveMap;
        clone.IsTransparent = IsTransparent;
        clone.DoubleSided = DoubleSided;
        clone.TextureScale = TextureScale;
        clone.TextureOffset = TextureOffset;
        clone._customParameters = new Dictionary<string, object>(_customParameters);
        return clone;
    }
}

/// <summary>
/// Predefined material presets
/// </summary>
public static class MaterialPresets
{
    public static Material CreateDefault()
    {
        return new Material("Default")
        {
            DiffuseColor = Color.White,
            Roughness = 0.5f,
            Metallic = 0.0f
        };
    }
    
    public static Material CreateMetal()
    {
        return new Material("Metal")
        {
            DiffuseColor = new Color(200, 200, 200),
            Roughness = 0.2f,
            Metallic = 1.0f,
            Specular = 0.9f,
            SpecularPower = 128.0f
        };
    }
    
    public static Material CreatePlastic()
    {
        return new Material("Plastic")
        {
            DiffuseColor = Color.White,
            Roughness = 0.3f,
            Metallic = 0.0f,
            Specular = 0.4f,
            SpecularPower = 64.0f
        };
    }
    
    public static Material CreateWood()
    {
        return new Material("Wood")
        {
            DiffuseColor = new Color(139, 90, 43),
            Roughness = 0.8f,
            Metallic = 0.0f,
            Specular = 0.1f
        };
    }
    
    public static Material CreateGlass()
    {
        return new Material("Glass")
        {
            DiffuseColor = new Color(255, 255, 255, 100),
            Roughness = 0.05f,
            Metallic = 0.0f,
            Specular = 0.95f,
            SpecularPower = 256.0f,
            Alpha = 0.4f,
            IsTransparent = true
        };
    }
    
    public static Material CreateEmissive(Color color, float intensity = 1.0f)
    {
        return new Material("Emissive")
        {
            DiffuseColor = color,
            EmissiveColor = color,
            Emission = intensity,
            Roughness = 1.0f
        };
    }
    
    public static Material CreateSkin()
    {
        return new Material("Skin")
        {
            DiffuseColor = new Color(255, 220, 177),
            Roughness = 0.6f,
            Metallic = 0.0f,
            Specular = 0.3f,
            SpecularPower = 16.0f
        };
    }
    
    public static Material CreateFabric()
    {
        return new Material("Fabric")
        {
            DiffuseColor = new Color(100, 100, 150),
            Roughness = 0.9f,
            Metallic = 0.0f,
            Specular = 0.05f
        };
    }
}
