using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Mono3DGameEngine.Graphics;

/// <summary>
/// Shader wrapper for custom shaders
/// </summary>
public class Shader
{
    public string Name { get; set; }
    public Effect Effect { get; private set; }
    
    private Dictionary<string, object> _parameters = new Dictionary<string, object>();
    
    public Shader(Effect effect, string name = "Custom Shader")
    {
        Effect = effect;
        Name = name;
    }
    
    /// <summary>
    /// Set a shader parameter
    /// </summary>
    public void SetParameter(string name, object value)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Shader parameter name cannot be empty.", nameof(name));

        _parameters[name] = value;
        SetEffectParameter(Effect, name, value);
    }

    internal void ApplyTo(Effect effect)
    {
        if (effect == null)
            throw new ArgumentNullException(nameof(effect));

        foreach (KeyValuePair<string, object> parameter in _parameters)
            SetEffectParameter(effect, parameter.Key, parameter.Value);
    }

    internal static void SetEffectTextureParameter(Effect effect, string name, Texture texture)
    {
        EffectParameter parameter = effect?.Parameters[name];
        if (parameter != null)
            parameter.SetValue(texture);
    }

    internal static void SetEffectParameter(Effect effect, string name, object value)
    {
        EffectParameter parameter = effect?.Parameters[name];
        if (parameter == null)
            return;

        switch (value)
        {
            case bool boolean:
                parameter.SetValue(boolean);
                break;
            case int integer:
                parameter.SetValue(integer);
                break;
            case float scalar:
                parameter.SetValue(scalar);
                break;
            case Vector2 vector2:
                parameter.SetValue(vector2);
                break;
            case Vector3 vector3:
                parameter.SetValue(vector3);
                break;
            case Vector4 vector4:
                parameter.SetValue(vector4);
                break;
            case Vector4[] vector4Array:
                parameter.SetValue(vector4Array);
                break;
            case float[] floatArray:
                parameter.SetValue(floatArray);
                break;
            case Matrix matrix:
                parameter.SetValue(matrix);
                break;
            case Texture2D texture:
                parameter.SetValue(texture);
                break;
            case Color color:
                parameter.SetValue(color.ToVector4());
                break;
        }
    }

    /// <summary>
    /// Get a shader parameter
    /// </summary>
    public T GetParameter<T>(string name)
    {
        if (_parameters.TryGetValue(name, out object value))
        {
            return (T)value;
        }
        return default(T);
    }
    
    /// <summary>
    /// Apply this shader (set it as the current effect)
    /// </summary>
    public void Apply()
    {
        if (Effect != null)
        {
            foreach (var pass in Effect.CurrentTechnique.Passes)
            {
                pass.Apply();
            }
        }
    }
}
