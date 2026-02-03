using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Mono3DGameEngine.Core;
using Mono3DGameEngine.Scene;
using Mono3DGameEngine.Resources;

namespace Mono3DGameEngine.Game;

/// <summary>
/// Base class for all games using Mono3DGameEngine
/// Provides core engine functionality and manages the game loop
/// </summary>
public class GameBase : Microsoft.Xna.Framework.Game
{
    private GraphicsDeviceManager _graphics;
    
    /// <summary>
    /// Scene manager for handling multiple scenes
    /// </summary>
    public SceneManager SceneManager { get; private set; }
    
    /// <summary>
    /// Resource manager for loading and caching assets
    /// </summary>
    public ResourceManager ResourceManager { get; private set; }
    
    /// <summary>
    /// Graphics device manager
    /// </summary>
    public GraphicsDeviceManager Graphics => _graphics;

    public GameBase()
    {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        
        // Default resolution
        _graphics.PreferredBackBufferWidth = 1280;
        _graphics.PreferredBackBufferHeight = 720;
        
        SceneManager = new SceneManager();
    }

    protected override void Initialize()
    {
        // Initialize core systems
        Mono3DGameEngine.Graphics.EngineServices.GraphicsDevice = GraphicsDevice;
        Screen.Initialize(_graphics, GraphicsDevice);
        
        base.Initialize();
    }

    protected override void LoadContent()
    {
        ResourceManager = new ResourceManager(Content);
        base.LoadContent();
    }

    protected override void Update(GameTime gameTime)
    {
        // Update core systems
        Time.Update(gameTime);
        Input.Update();
        
        // Exit on Escape key
        if (Input.IsKeyPressed(Keys.Escape))
            Exit();

        // Update current scene
        SceneManager.Update(gameTime);

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.CornflowerBlue);

        // Draw current scene
        SceneManager.Draw(gameTime);

        base.Draw(gameTime);
    }
    
    protected override void UnloadContent()
    {
        ResourceManager?.UnloadAll();
        base.UnloadContent();
    }
}
