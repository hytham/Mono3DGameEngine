using Microsoft.Xna.Framework;
using Mono3DGameEngine.Graphics;
using Mono3DGameEngine.Scene;

using Mono3DGameEngine.Game;

MyGame game = new MyGame();
game.Run();

public class MyGame : GameBase
{
    protected override void Initialize()
    {
        base.Initialize();

        // Create and load your first scene
        var scene = new MainScene();
        SceneManager.RegisterScene("Main", scene);
        SceneManager.LoadScene("Main");
        scene.Initialize();
    }
}

public class MainScene : Scene
{
    public override void Initialize()
    {
        // Create a camera
        var camera = new GameObject("Camera");
        camera.Transform.Position = new Vector3(0, 3, 10);
        camera.AddComponent<Camera>();
        camera.AddComponent<FirstPersonCamera>();
        AddGameObject(camera);

        // Create a cube
        var cube = new GameObject("Cube");
        cube.Transform.Position = new Vector3(0, 1, 0);
        var renderer = cube.AddComponent<PrimitiveRenderer>();
        renderer.Type = PrimitiveRenderer.PrimitiveType.Cube;
        renderer.Color = Color.Red;
        AddGameObject(cube);

        base.Initialize();
    }
}