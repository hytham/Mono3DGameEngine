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
        _parameters[name] = value;
        
        // Try to set the parameter on the effect
        var param = Effect?.Parameters[name];
        if (param != null)
        {
            switch (value)
            {
                case bool b:
                    param.SetValue(b);
                    break;
                case int i:
                    param.SetValue(i);
                    break;
                case float f:
                    param.SetValue(f);
                    break;
                case Vector2 v2:
                    param.SetValue(v2);
                    break;
                case Vector3 v3:
                    param.SetValue(v3);
                    break;
                case Vector4 v4:
                    param.SetValue(v4);
                    break;
                case Matrix m:
                    param.SetValue(m);
                    break;
                case Texture2D t:
                    param.SetValue(t);
                    break;
                case Color c:
                    param.SetValue(c.ToVector4());
                    break;
            }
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
