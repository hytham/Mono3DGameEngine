using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Mono3DGameEngine.Scene;

/// <summary>
/// Base class for all game objects in the scene
/// </summary>
public class GameObject
{
    public string Name { get; set; }
    public string Tag { get; set; }
    public bool IsActive { get; set; } = true;
    public Scene Scene { get; internal set; }
    
    public Transform Transform { get; private set; }
    
    private List<Component> _components = new List<Component>();
    
    public GameObject(string name = "GameObject")
    {
        Name = name;
        Transform = new Transform(this);
    }
    
    /// <summary>
    /// Add a component to this GameObject
    /// </summary>
    public T AddComponent<T>() where T : Component, new()
    {
        T component = new T();
        component.GameObject = this;
        _components.Add(component);
        component.Initialize();
        return component;
    }
    
    /// <summary>
    /// Get the first component of type T
    /// </summary>
    public T GetComponent<T>() where T : Component
    {
        foreach (var component in _components)
        {
            if (component is T)
            {
                return component as T;
            }
        }
        return null;
    }
    
    /// <summary>
    /// Get all components of type T
    /// </summary>
    public List<T> GetComponents<T>() where T : Component
    {
        List<T> result = new List<T>();
        foreach (var component in _components)
        {
            if (component is T)
            {
                result.Add(component as T);
            }
        }
        return result;
    }
    
    /// <summary>
    /// Remove a component
    /// </summary>
    public void RemoveComponent(Component component)
    {
        component.Destroy();
        _components.Remove(component);
    }
    
    public virtual void Update(GameTime gameTime)
    {
        foreach (var component in _components)
        {
            if (component.IsEnabled)
            {
                component.Update(gameTime);
            }
        }
    }
    
    public virtual void Draw(GameTime gameTime)
    {
        foreach (var component in _components)
        {
            if (component.IsEnabled)
            {
                component.Draw(gameTime);
            }
        }
    }
    
    /// <summary>
    /// Destroy this GameObject
    /// </summary>
    public void Destroy()
    {
        Scene?.RemoveGameObject(this);
        foreach (var component in _components)
        {
            component.Destroy();
        }
        _components.Clear();
    }
}
