using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;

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
    public bool IsDestroyed { get; private set; }
    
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
        if (IsDestroyed)
            throw new InvalidOperationException("Components cannot be added to a destroyed GameObject.");

        T component = new T();
        component.GameObject = this;
        _components.Add(component);
        try
        {
            component.Initialize();
            if (!_components.Contains(component))
                throw new InvalidOperationException("The component was detached while it was initializing.");
        }
        catch (Exception initializationException)
        {
            _components.Remove(component);
            try
            {
                component.DestroyComponent();
            }
            catch (Exception cleanupException)
            {
                component.GameObject = null;
                throw new AggregateException(
                    "Component initialization and cleanup both failed.",
                    initializationException,
                    cleanupException);
            }

            component.GameObject = null;
            throw;
        }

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
        if (component == null)
            throw new ArgumentNullException(nameof(component));
        if (!_components.Remove(component))
            throw new InvalidOperationException("The component is not attached to this GameObject.");

        try
        {
            component.DestroyComponent();
        }
        finally
        {
            component.GameObject = null;
        }
    }
    
    public virtual void Update(GameTime gameTime)
    {
        if (IsDestroyed || !IsActive)
            return;

        foreach (Component component in _components.ToArray())
        {
            if (_components.Contains(component) && component.IsEnabled)
            {
                component.Update(gameTime);
            }
        }
    }
    
    public virtual void Draw(GameTime gameTime)
    {
        if (IsDestroyed || !IsActive)
            return;

        foreach (Component component in _components.ToArray())
        {
            if (_components.Contains(component) && component.IsEnabled)
                component.Draw(gameTime);
        }
    }

    internal void DrawNonRenderQueueComponents(GameTime gameTime)
    {
        if (IsDestroyed || !IsActive)
            return;

        foreach (Component component in _components.ToArray())
        {
            if (_components.Contains(component) && component.IsEnabled && component is not IRenderQueueComponent)
                component.Draw(gameTime);
        }
    }

    internal IEnumerable<IRenderQueueComponent> GetRenderQueueComponents()
    {
        foreach (Component component in _components.ToArray())
        {
            if (_components.Contains(component) && component.IsEnabled && component is IRenderQueueComponent renderComponent)
                yield return renderComponent;
        }
    }
    
    /// <summary>
    /// Destroy this GameObject
    /// </summary>
    public void Destroy()
    {
        if (IsDestroyed)
            return;

        IsDestroyed = true;
        Scene?.RemoveGameObject(this);
        List<Exception> errors = null;
        foreach (Component component in _components.ToArray())
        {
            if (!_components.Remove(component))
                continue;

            try
            {
                component.DestroyComponent();
            }
            catch (Exception exception)
            {
                (errors ??= new List<Exception>()).Add(exception);
            }
            finally
            {
                component.GameObject = null;
            }
        }

        if (errors != null)
            throw new AggregateException("One or more components failed to destroy.", errors);
    }
}
