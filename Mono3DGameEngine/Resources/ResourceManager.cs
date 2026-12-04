using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Mono3DGameEngine.Graphics;

namespace Mono3DGameEngine.Resources;

/// <summary>
/// Manages loading and caching of game resources
/// </summary>
public class ResourceManager
{
    private ContentManager _contentManager;
    private Dictionary<string, object> _cache = new Dictionary<string, object>();
    private Shader _forwardPbrShader;
    
    public ContentManager ContentManager => _contentManager;
    
    public ResourceManager(ContentManager contentManager)
    {
        _contentManager = contentManager;
    }
    
    /// <summary>
    /// Load a resource of type T
    /// </summary>
    public T Load<T>(string assetName)
    {
        string key = typeof(T).Name + ":" + assetName;
        
        if (_cache.TryGetValue(key, out object cached))
        {
            return (T)cached;
        }
        
        T resource = _contentManager.Load<T>(assetName);
        _cache[key] = resource;
        return resource;
    }
    
    /// <summary>
    /// Load a texture
    /// </summary>
    public Texture2D LoadTexture(string assetName)
    {
        return Load<Texture2D>(assetName);
    }
    
    /// <summary>
    /// Load a 3D model
    /// </summary>
    public Model LoadModel(string assetName)
    {
        return Load<Model>(assetName);
    }
    
    /// <summary>
    /// Load an effect/shader
    /// </summary>
    public Effect LoadEffect(string assetName)
    {
        return Load<Effect>(assetName);
    }

    /// <summary>
    /// Load the Player's built-in DesktopGL metallic-roughness forward shader.
    /// </summary>
    public Shader LoadForwardPbrShader()
    {
        return _forwardPbrShader ??= new Shader(LoadEffect("Effects/ForwardPbr"), "Forward PBR");
    }

    /// <summary>
    /// Unload a specific resource
    /// </summary>
    public void Unload(string assetName, Type type)
    {
        string key = type.Name + ":" + assetName;
        _cache.Remove(key);
        if (type == typeof(Effect) && assetName.Equals("Effects/ForwardPbr", StringComparison.Ordinal))
            _forwardPbrShader = null;
    }
    
    /// <summary>
    /// Unload all cached resources
    /// </summary>
    public void UnloadAll()
    {
        _cache.Clear();
        _forwardPbrShader = null;
        _contentManager.Unload();
    }
    
    /// <summary>
    /// Check if a resource is loaded
    /// </summary>
    public bool IsLoaded(string assetName, Type type)
    {
        string key = type.Name + ":" + assetName;
        return _cache.ContainsKey(key);
    }
}
