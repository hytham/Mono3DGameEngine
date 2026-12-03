using System;
using Microsoft.Xna.Framework;

namespace Mono3DGameEngine.Scene;

/// <summary>
/// Base class for all components that can be attached to GameObjects
/// </summary>
public abstract class Component
{
    private bool _destroyCallbackInvoked;

    public GameObject GameObject { get; internal set; }
    public Transform Transform => GameObject?.Transform;
    public bool IsEnabled { get; set; } = true;
    
    /// <summary>
    /// Called when the component is added to a GameObject
    /// </summary>
    public virtual void Initialize() { }
    
    /// <summary>
    /// Called every frame
    /// </summary>
    public virtual void Update(GameTime gameTime) { }
    
    /// <summary>
    /// Called every frame for rendering
    /// </summary>
    public virtual void Draw(GameTime gameTime) { }
    
    /// <summary>
    /// Called when the component is destroyed
    /// </summary>
    public virtual void Destroy() { }

    internal void DestroyComponent()
    {
        if (_destroyCallbackInvoked)
            return;

        _destroyCallbackInvoked = true;
        Destroy();
    }
}
