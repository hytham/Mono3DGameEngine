using System;
using System.Collections.Generic;
using System.Text;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Mono3DGameEngine.Graphics;

/// <summary>
/// SimpleSL (Simple Shading Language) - Easy-to-learn material shader language
/// 
/// Example SimpleSL Material:
/// 
/// material "GlowingMetal" {
///     color: rgb(200, 200, 200)
///     metallic: 0.9
///     roughness: 0.2
///     emission: rgb(255, 100, 0) * 0.5
///     
///     texture diffuse: "metal_albedo.png"
///     texture normal: "metal_normal.png"
///     
///     shader: {
///         // Custom shader code using simple syntax
///         finalColor = diffuse * lightColor
///         finalColor += emission
///     }
/// }
/// </summary>
public class SimpleSL
{
    /// <summary>
    /// Parse SimpleSL shader code and create a Material
    /// </summary>
    public static Material ParseMaterial(string sslCode)
    {
        var parser = new SimpleSLParser();
        return parser.Parse(sslCode);
    }
    
    /// <summary>
    /// Create a material from a simple template
    /// </summary>
    public static Material FromTemplate(string template, params object[] parameters)
    {
        string code = string.Format(template, parameters);
        return ParseMaterial(code);
    }
}

/// <summary>
/// SimpleSL Parser - Converts SimpleSL code to Material objects
/// </summary>
internal class SimpleSLParser
{
    public Material Parse(string code)
    {
        Material material = new Material();
        
        // Remove comments
        code = RemoveComments(code);
        
        // Extract material name
        var nameMatch = System.Text.RegularExpressions.Regex.Match(code, @"material\s+""([^""]+)""");
        if (nameMatch.Success)
        {
            material.Name = nameMatch.Groups[1].Value;
        }
        
        // Parse properties
        ParseProperties(code, material);
        
        return material;
    }
    
    private string RemoveComments(string code)
    {
        // Remove single-line comments
        code = System.Text.RegularExpressions.Regex.Replace(code, @"//.*$", "", 
            System.Text.RegularExpressions.RegexOptions.Multiline);
        
        // Remove multi-line comments
        code = System.Text.RegularExpressions.Regex.Replace(code, @"/\*.*?\*/", "", 
            System.Text.RegularExpressions.RegexOptions.Singleline);
        
        return code;
    }
    
    private void ParseProperties(string code, Material material)
    {
        // Parse color
        var colorMatch = System.Text.RegularExpressions.Regex.Match(code, @"color:\s*rgb\((\d+),\s*(\d+),\s*(\d+)\)");
        if (colorMatch.Success)
        {
            int r = int.Parse(colorMatch.Groups[1].Value);
            int g = int.Parse(colorMatch.Groups[2].Value);
            int b = int.Parse(colorMatch.Groups[3].Value);
            material.DiffuseColor = new Color(r, g, b);
        }
        
        // Parse rgba color
        var rgbaMatch = System.Text.RegularExpressions.Regex.Match(code, @"color:\s*rgba\((\d+),\s*(\d+),\s*(\d+),\s*(\d+)\)");
        if (rgbaMatch.Success)
        {
            int r = int.Parse(rgbaMatch.Groups[1].Value);
            int g = int.Parse(rgbaMatch.Groups[2].Value);
            int b = int.Parse(rgbaMatch.Groups[3].Value);
            int a = int.Parse(rgbaMatch.Groups[4].Value);
            material.DiffuseColor = new Color(r, g, b, a);
            material.Alpha = a / 255f;
        }
        
        // Parse metallic
        var metallicMatch = System.Text.RegularExpressions.Regex.Match(code, @"metallic:\s*([\d.]+)");
        if (metallicMatch.Success)
        {
            material.Metallic = float.Parse(metallicMatch.Groups[1].Value);
        }
        
        // Parse roughness
        var roughnessMatch = System.Text.RegularExpressions.Regex.Match(code, @"roughness:\s*([\d.]+)");
        if (roughnessMatch.Success)
        {
            material.Roughness = float.Parse(roughnessMatch.Groups[1].Value);
        }
        
        // Parse specular
        var specularMatch = System.Text.RegularExpressions.Regex.Match(code, @"specular:\s*([\d.]+)");
        if (specularMatch.Success)
        {
            material.Specular = float.Parse(specularMatch.Groups[1].Value);
        }
        
        // Parse emission color and intensity
        var emissionMatch = System.Text.RegularExpressions.Regex.Match(code, 
            @"emission:\s*rgb\((\d+),\s*(\d+),\s*(\d+)\)\s*\*\s*([\d.]+)");
        if (emissionMatch.Success)
        {
            int r = int.Parse(emissionMatch.Groups[1].Value);
            int g = int.Parse(emissionMatch.Groups[2].Value);
            int b = int.Parse(emissionMatch.Groups[3].Value);
            float intensity = float.Parse(emissionMatch.Groups[4].Value);
            
            material.EmissiveColor = new Color(r, g, b);
            material.Emission = intensity;
        }
        
        // Parse double-sided
        if (code.Contains("doubleSided: true"))
        {
            material.DoubleSided = true;
        }
        
        // Parse transparent
        if (code.Contains("transparent: true"))
        {
            material.IsTransparent = true;
        }
    }
}

/// <summary>
/// SimpleSL Builder - Fluent API for creating materials with SimpleSL-like syntax
/// </summary>
public class MaterialBuilder
{
    private Material _material;
    
    public MaterialBuilder(string name = "Custom Material")
    {
        _material = new Material(name);
    }
    
    public MaterialBuilder Color(int r, int g, int b)
    {
        _material.DiffuseColor = new Color(r, g, b);
        return this;
    }
    
    public MaterialBuilder Color(Color color)
    {
        _material.DiffuseColor = color;
        return this;
    }
    
    public MaterialBuilder Alpha(float alpha)
    {
        _material.Alpha = alpha;
        return this;
    }
    
    public MaterialBuilder Metallic(float value)
    {
        _material.Metallic = value;
        return this;
    }
    
    public MaterialBuilder Roughness(float value)
    {
        _material.Roughness = value;
        return this;
    }
    
    public MaterialBuilder Specular(float value, float power = 32f)
    {
        _material.Specular = value;
        _material.SpecularPower = power;
        return this;
    }
    
    public MaterialBuilder Emission(Color color, float intensity = 1.0f)
    {
        _material.EmissiveColor = color;
        _material.Emission = intensity;
        return this;
    }
    
    public MaterialBuilder Texture(Texture2D texture)
    {
        _material.DiffuseTexture = texture;
        return this;
    }
    
    public MaterialBuilder NormalMap(Texture2D texture)
    {
        _material.NormalMap = texture;
        _material.UseNormalMap = true;
        return this;
    }
    
    public MaterialBuilder SpecularMap(Texture2D texture)
    {
        _material.SpecularMap = texture;
        _material.UseSpecularMap = true;
        return this;
    }
    
    public MaterialBuilder DoubleSided(bool value = true)
    {
        _material.DoubleSided = value;
        return this;
    }
    
    public MaterialBuilder Transparent(bool value = true)
    {
        _material.IsTransparent = value;
        return this;
    }
    
    public MaterialBuilder TextureScale(float x, float y)
    {
        _material.TextureScale = new Vector2(x, y);
        return this;
    }
    
    public MaterialBuilder TextureOffset(float x, float y)
    {
        _material.TextureOffset = new Vector2(x, y);
        return this;
    }
    
    public MaterialBuilder SetParameter(string name, object value)
    {
        _material.SetParameter(name, value);
        return this;
    }
    
    public Material Build()
    {
        return _material;
    }
}
