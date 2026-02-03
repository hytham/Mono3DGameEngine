using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Mono3DGameEngine.Scene;

/// <summary>
/// Manages game scenes and scene transitions
/// </summary>
public class SceneManager
{
    private Dictionary<string, Scene> _scenes = new Dictionary<string, Scene>();
    private Scene _currentScene;
    private Scene _nextScene;
    private bool _isTransitioning;
    
    public Scene CurrentScene => _currentScene;
    
    /// <summary>
    /// Registers a scene with a unique name
    /// </summary>
    public void RegisterScene(string name, Scene scene)
    {
        if (!_scenes.ContainsKey(name))
        {
            _scenes.Add(name, scene);
            scene.Name = name;
        }
    }
    
    /// <summary>
    /// Loads and activates a scene by name
    /// </summary>
    public void LoadScene(string name)
    {
        if (_scenes.TryGetValue(name, out Scene scene))
        {
            _nextScene = scene;
            _isTransitioning = true;
        }
        else
        {
            throw new ArgumentException($"Scene '{name}' not found");
        }
    }
    
    /// <summary>
    /// Gets a scene by name
    /// </summary>
    public Scene GetScene(string name)
    {
        _scenes.TryGetValue(name, out Scene scene);
        return scene;
    }
    
    public void Update(GameTime gameTime)
    {
        if (_isTransitioning)
        {
            _currentScene?.OnExit();
            _currentScene = _nextScene;
            _currentScene?.OnEnter();
            _nextScene = null;
            _isTransitioning = false;
        }
        
        _currentScene?.Update(gameTime);
    }
    
    public void Draw(GameTime gameTime)
    {
        _currentScene?.Draw(gameTime);
    }
}

/// <summary>
/// Base class for all game scenes
/// </summary>
public abstract class Scene
{
    public string Name { get; internal set; }
    public List<GameObject> GameObjects { get; private set; } = new List<GameObject>();
    
    /// <summary>
    /// Called when the scene becomes active
    /// </summary>
    public virtual void OnEnter() { }
    
    /// <summary>
    /// Called when the scene is deactivated
    /// </summary>
    public virtual void OnExit() { }
    
    /// <summary>
    /// Initialize the scene
    /// </summary>
    public virtual void Initialize() { }
    
    /// <summary>
    /// Load scene content
    /// </summary>
    public virtual void LoadContent() { }
    
    /// <summary>
    /// Update scene logic
    /// </summary>
    public virtual void Update(GameTime gameTime)
    {
        for (int i = GameObjects.Count - 1; i >= 0; i--)
        {
            if (i < GameObjects.Count && GameObjects[i].IsActive)
            {
                GameObjects[i].Update(gameTime);
            }
        }
    }
    
    /// <summary>
    /// Draw scene
    /// </summary>
    public virtual void Draw(GameTime gameTime)
    {
        foreach (var gameObject in GameObjects)
        {
            if (gameObject.IsActive)
            {
                gameObject.Draw(gameTime);
            }
        }
    }
    
    /// <summary>
    /// Add a GameObject to the scene
    /// </summary>
    public void AddGameObject(GameObject gameObject)
    {
        gameObject.Scene = this;
        GameObjects.Add(gameObject);
    }
    
    /// <summary>
    /// Remove a GameObject from the scene
    /// </summary>
    public void RemoveGameObject(GameObject gameObject)
    {
        gameObject.Scene = null;
        GameObjects.Remove(gameObject);
    }
    
    /// <summary>
    /// Find all GameObjects with a specific tag
    /// </summary>
    public List<GameObject> FindGameObjectsWithTag(string tag)
    {
        List<GameObject> result = new List<GameObject>();
        foreach (var gameObject in GameObjects)
        {
            if (gameObject.Tag == tag)
            {
                result.Add(gameObject);
            }
        }
        return result;
    }
    
    /// <summary>
    /// Find the first GameObject with a specific tag
    /// </summary>
    public GameObject FindGameObjectWithTag(string tag)
    {
        foreach (var gameObject in GameObjects)
        {
            if (gameObject.Tag == tag)
            {
                return gameObject;
            }
        }
        return null;
    }
}
