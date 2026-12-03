using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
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
    private readonly HashSet<Scene> _additiveScenes = new(ReferenceEqualityComparer.Instance);
    private bool _isTransitioning;
    
    public Scene CurrentScene => _currentScene;
    
    /// <summary>
    /// Registers a scene with a unique name
    /// </summary>
    public void RegisterScene(string name, Scene scene)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Scene name cannot be empty.", nameof(name));
        if (scene == null)
            throw new ArgumentNullException(nameof(scene));
        if (_scenes.TryGetValue(name, out Scene existing))
        {
            if (ReferenceEquals(existing, scene))
                return;
            throw new ArgumentException($"A different scene is already registered as '{name}'.", nameof(name));
        }
        if (_scenes.Values.Any(registeredScene => ReferenceEquals(registeredScene, scene)))
            throw new ArgumentException("A scene instance cannot be registered under multiple names.", nameof(scene));

        _scenes.Add(name, scene);
        scene.Name = name;
    }
    
    /// <summary>
    /// Loads and activates a scene by name
    /// </summary>
    public void LoadScene(string name)
    {
        if (!_scenes.TryGetValue(name, out Scene scene))
            throw new ArgumentException($"Scene '{name}' not found");

        if (ReferenceEquals(scene, _currentScene))
        {
            _nextScene = null;
            _isTransitioning = false;
            return;
        }

        _nextScene = scene;
        _isTransitioning = true;
    }
    
    /// <summary>
    /// Gets a scene by name
    /// </summary>
    public Scene GetScene(string name)
    {
        _scenes.TryGetValue(name, out Scene scene);
        return scene;
    }

    /// <summary>
    /// Activates a registered scene in addition to the current primary scene.
    /// </summary>
    public async Task<Scene> LoadSceneAsync(
        string name,
        Func<CancellationToken, Task<Scene>> loader,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Scene name cannot be empty.", nameof(name));
        if (loader == null)
            throw new ArgumentNullException(nameof(loader));

        if (_scenes.TryGetValue(name, out Scene registered))
        {
            LoadScene(name);
            return registered;
        }

        Scene scene = await loader(cancellationToken).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        if (scene == null)
            throw new InvalidOperationException("Scene loader returned null.");

        RegisterScene(name, scene);
        LoadScene(name);
        return scene;
    }

    public async Task<Scene> LoadAdditiveSceneAsync(
        string name,
        Func<CancellationToken, Task<Scene>> loader,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Scene name cannot be empty.", nameof(name));
        if (loader == null)
            throw new ArgumentNullException(nameof(loader));

        if (_scenes.TryGetValue(name, out Scene registered))
        {
            LoadAdditiveScene(name);
            return registered;
        }

        Scene scene = await loader(cancellationToken).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        if (scene == null)
            throw new InvalidOperationException("Scene loader returned null.");

        RegisterScene(name, scene);
        LoadAdditiveScene(name);
        return scene;
    }

    public async Task UnloadAdditiveSceneAsync(
        string name,
        CancellationToken cancellationToken = default,
        Func<Scene, Task> unloadAction = null)
    {
        if (!_scenes.TryGetValue(name, out Scene scene))
            throw new ArgumentException($"Scene '{name}' not found", nameof(name));

        cancellationToken.ThrowIfCancellationRequested();
        if (unloadAction != null)
            await unloadAction(scene).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        UnloadAdditiveScene(name);
    }

    public void LoadAdditiveScene(string name)
    {
        if (!_scenes.TryGetValue(name, out Scene scene))
            throw new ArgumentException($"Scene '{name}' not found", nameof(name));
        if (ReferenceEquals(scene, _currentScene))
            throw new InvalidOperationException("The current primary scene cannot also be loaded additively.");
        if (_additiveScenes.Contains(scene))
            return;

        try
        {
            scene.OnEnter();
        }
        catch
        {
            _additiveScenes.Remove(scene);
            throw;
        }

        _additiveScenes.Add(scene);
    }

    /// <summary>
    /// Deactivates an additive scene and removes it from update/draw processing.
    /// </summary>
    public void UnloadAdditiveScene(string name)
    {
        if (!_scenes.TryGetValue(name, out Scene scene))
            throw new ArgumentException($"Scene '{name}' not found", nameof(name));
        if (!_additiveScenes.Contains(scene))
            return;

        try
        {
            scene.OnExit();
        }
        catch
        {
            throw;
        }
        _additiveScenes.Remove(scene);
    }

    public IReadOnlyCollection<Scene> AdditiveScenes => _additiveScenes;

    public void Update(GameTime gameTime)
    {
        if (_isTransitioning)
        {
            Scene previousScene = _currentScene;
            Scene nextScene = _nextScene;
            _nextScene = null;
            _isTransitioning = false;

            try
            {
                previousScene?.OnExit();
            }
            catch (Exception exitException)
            {
                try
                {
                    previousScene?.OnEnter();
                }
                catch (Exception rollbackException)
                {
                    throw new AggregateException(
                        "Scene deactivation and restoration both failed.",
                        exitException,
                        rollbackException);
                }

                throw;
            }

            try
            {
                nextScene?.OnEnter();
            }
            catch (Exception enterException)
            {
                try
                {
                    previousScene?.OnEnter();
                }
                catch (Exception rollbackException)
                {
                    throw new AggregateException(
                        "Scene activation and restoration both failed.",
                        enterException,
                        rollbackException);
                }

                throw;
            }

            _currentScene = nextScene;
        }
        
        _currentScene?.Update(gameTime);
        foreach (Scene additiveScene in _additiveScenes.ToArray())
            additiveScene.Update(gameTime);
    }

    public void Draw(GameTime gameTime)
    {
        _currentScene?.Draw(gameTime);
        foreach (Scene additiveScene in _additiveScenes.ToArray())
            additiveScene.Draw(gameTime);
    }
}

/// <summary>
/// Base class for all game scenes
/// </summary>
public abstract class Scene
{
    public string Name { get; set; }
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
        foreach (GameObject gameObject in GameObjects.ToArray())
        {
            if (gameObject.Scene == this && gameObject.IsActive && !gameObject.IsDestroyed)
                gameObject.Update(gameTime);
        }
    }
    
    /// <summary>
    /// Draw scene
    /// </summary>
    public virtual void Draw(GameTime gameTime)
    {
        foreach (GameObject gameObject in GameObjects.ToArray())
        {
            if (gameObject.Scene == this && gameObject.IsActive && !gameObject.IsDestroyed)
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
        if (gameObject == null)
            throw new ArgumentNullException(nameof(gameObject));
        if (gameObject.IsDestroyed)
            throw new InvalidOperationException("A destroyed GameObject cannot be added to a scene.");
        if (gameObject.Scene != null && !ReferenceEquals(gameObject.Scene, this))
            throw new InvalidOperationException("A GameObject cannot belong to more than one scene.");

        if (ReferenceEquals(gameObject.Scene, this))
        {
            if (!GameObjects.Contains(gameObject))
                GameObjects.Add(gameObject);
            return;
        }

        gameObject.Scene = this;
        GameObjects.Add(gameObject);
    }
    
    /// <summary>
    /// Remove a GameObject from the scene
    /// </summary>
    public void RemoveGameObject(GameObject gameObject)
    {
        if (gameObject == null)
            throw new ArgumentNullException(nameof(gameObject));
        if (!ReferenceEquals(gameObject.Scene, this))
            return;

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
