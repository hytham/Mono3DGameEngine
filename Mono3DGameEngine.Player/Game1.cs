using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Mono3DGameEngine.Game;
using Mono3DGameEngine.Scene;
using Mono3DGameEngine.Graphics;
using Mono3DGameEngine.Core;

namespace Mono3DGameEngine;

/// <summary>
/// Example game demonstrating the Mono3DGameEngine framework
/// </summary>
public class Game1 : GameBase
{
    private ExampleScene _exampleScene;
    
    protected override void Initialize()
    {
        base.Initialize();
        
        // Create and register the example scene
        _exampleScene = new ExampleScene();
        SceneManager.RegisterScene("Example", _exampleScene);
        
        // Load the example scene
        SceneManager.LoadScene("Example");
        
        // Initialize the scene
        _exampleScene.Initialize();
    }
    
    protected override void LoadContent()
    {
        base.LoadContent();
        _exampleScene.LoadContent();
    }
}

/// <summary>
/// Example scene with a 3D cube and camera
/// </summary>
public class ExampleScene : Scene.Scene
{
    private GameObject _camera;
    private GameObject _cube;
    private GameObject _ground;
    private GameObject _light;
    
    public override void Initialize()
    {
        // Create camera
        _camera = new GameObject("MainCamera");
        _camera.Transform.Position = new Vector3(0, 3, 10);
        _camera.AddComponent<Camera>();
        _camera.AddComponent<FirstPersonCamera>();
        AddGameObject(_camera);
        
        // Create a rotating cube
        _cube = new GameObject("Cube");
        _cube.Transform.Position = new Vector3(0, 1, 0);
        var cubeRenderer = _cube.AddComponent<PrimitiveRenderer>();
        cubeRenderer.Type = PrimitiveRenderer.PrimitiveType.Cube;
        cubeRenderer.Color = Color.Red;
        AddGameObject(_cube);
        
        // Create ground plane
        _ground = new GameObject("Ground");
        _ground.Transform.Position = new Vector3(0, 0, 0);
        _ground.Transform.Scale = new Vector3(20, 1, 20);
        var groundRenderer = _ground.AddComponent<PrimitiveRenderer>();
        groundRenderer.Type = PrimitiveRenderer.PrimitiveType.Plane;
        groundRenderer.Color = Color.Green;
        AddGameObject(_ground);
        
        // Create directional light
        _light = new GameObject("DirectionalLight");
        _light.Transform.Rotation = Quaternion.CreateFromYawPitchRoll(
            MathHelper.ToRadians(45),
            MathHelper.ToRadians(-45),
            0
        );
        _light.AddComponent<Mono3DGameEngine.Graphics.DirectionalLight>();
        AddGameObject(_light);
        
        base.Initialize();
    }
    
    public override void LoadContent()
    {
        base.LoadContent();
    }
    
    public override void Update(GameTime gameTime)
    {
        // Rotate the cube
        _cube.Transform.Rotate(new Vector3(0, 30, 15) * Time.DeltaTime, Space.World);
        
        base.Update(gameTime);
    }
    
    public override void Draw(GameTime gameTime)
    {
        base.Draw(gameTime);
    }
}

