# Mono3DGameEngine - Quick Start Guide

## Installation & Setup

### Prerequisites
- .NET 6.0 or higher
- MonoGame 3.8.1 or higher
- A code editor (Visual Studio, VS Code, Rider)

### Building the Project
```bash
dotnet restore Mono3DGameEngine.sln
dotnet build Mono3DGameEngine.sln
dotnet run --project Mono3DGameEngine.Player/Mono3DGameEngine.Player.csproj
```

When creating an application, reference the SDK project (or its future NuGet
package) rather than the runtime project directly:

```bash
dotnet add <your-game-project.csproj> reference Mono3DGameEngine.SDK/Mono3DGameEngine.SDK.csproj
```

---

## Your First Game in 5 Minutes

### Step 1: Create Your Game Class

```csharp
using Mono3DGameEngine.Game;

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
```

### Step 2: Create Your First Scene

```csharp
using Mono3DGameEngine.Scene;
using Mono3DGameEngine.Graphics;
using Microsoft.Xna.Framework;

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
```

### Step 3: Update the Player entry point

```csharp
using var game = new MyGame();
game.Run();
```

### Step 4: Run!

```bash
dotnet run --project Mono3DGameEngine.Player/Mono3DGameEngine.Player.csproj
```

**Controls:**
- W/A/S/D - Move camera
- E/Space - Move up
- Q/Ctrl - Move down
- Right Mouse + Drag - Look around
- Escape - Exit

---

## Common Tasks

### Adding a Rotating Object

```csharp
public class RotateComponent : Component
{
    public Vector3 RotationSpeed = new Vector3(0, 45, 0);
    
    public override void Update(GameTime gameTime)
    {
        Transform.Rotate(RotationSpeed * Time.DeltaTime, Space.World);
    }
}

// Usage:
var obj = new GameObject("RotatingCube");
obj.AddComponent<RotateComponent>();
```

### Adding Physics

```csharp
var ball = new GameObject("Ball");
ball.Transform.Position = new Vector3(0, 10, 0);

// Add physics
var rb = ball.AddComponent<Rigidbody>();
rb.UseGravity = true;
rb.Mass = 1.0f;

// Add collision
var collider = ball.AddComponent<SphereCollider>();
collider.Radius = 0.5f;

// Add rendering
var renderer = ball.AddComponent<PrimitiveRenderer>();
renderer.Type = PrimitiveRenderer.PrimitiveType.Sphere;
renderer.Color = Color.Blue;

AddGameObject(ball);
```

### Handling Input

```csharp
public override void Update(GameTime gameTime)
{
    if (Input.IsKeyPressed(Keys.Space))
    {
        // Jump
        var player = FindGameObjectWithTag("Player");
        var rb = player?.GetComponent<Rigidbody>();
        rb?.AddImpulse(new Vector3(0, 5, 0));
    }
    
    if (Input.IsLeftMousePressed())
    {
        // Shoot
        ShootProjectile();
    }
    
    base.Update(gameTime);
}
```

### Creating a Ground Plane

```csharp
var ground = new GameObject("Ground");
ground.Tag = "Ground";
ground.Transform.Position = Vector3.Zero;
ground.Transform.Scale = new Vector3(100, 1, 100);

var renderer = ground.AddComponent<PrimitiveRenderer>();
renderer.Type = PrimitiveRenderer.PrimitiveType.Plane;
renderer.Color = Color.ForestGreen;

AddGameObject(ground);
```

### Adding Lighting

```csharp
// Directional light (sun)
var sun = new GameObject("Sun");
sun.Transform.Rotation = Quaternion.CreateFromYawPitchRoll(
    MathHelper.ToRadians(45),
    MathHelper.ToRadians(-45),
    0
);
var dirLight = sun.AddComponent<Mono3DGameEngine.Graphics.DirectionalLight>();
dirLight.Color = Color.White;
dirLight.Intensity = 1.0f;
AddGameObject(sun);

// Point light (lamp)
var lamp = new GameObject("Lamp");
lamp.Transform.Position = new Vector3(0, 5, 0);
var pointLight = lamp.AddComponent<PointLight>();
pointLight.Color = Color.Yellow;
pointLight.Range = 10.0f;
pointLight.Intensity = 1.0f;
AddGameObject(lamp);
```

### Using Random Utilities

```csharp
using Mono3DGameEngine.Utils;

// Random position
Vector3 randomPos = new Vector3(
    RandomUtils.Range(-10f, 10f),
    RandomUtils.Range(0f, 5f),
    RandomUtils.Range(-10f, 10f)
);

// Random color
Color randomColor = RandomUtils.Choose(Color.Red, Color.Blue, Color.Green);

// Random boolean
if (RandomUtils.Bool)
{
    // 50% chance
}
```

### Loading Custom Models

```csharp
protected override void LoadContent()
{
    base.LoadContent();
    
    // Load model
    Model myModel = ResourceManager.LoadModel("Models/MyModel");
    
    // Create GameObject with model
    var obj = new GameObject("MyModel");
    var renderer = obj.AddComponent<MeshRenderer>();
    renderer.Model = myModel;
    AddGameObject(obj);
}
```

### Scene Transitions

```csharp
// In GameBase Initialize:
var mainMenu = new MainMenuScene();
var gameScene = new GameScene();

SceneManager.RegisterScene("MainMenu", mainMenu);
SceneManager.RegisterScene("Game", gameScene);

SceneManager.LoadScene("MainMenu");

// Later, to switch scenes:
SceneManager.LoadScene("Game");
```

---

## Tips & Best Practices

### Performance
- Use `GetComponent<T>()` sparingly in Update() - cache the reference
- Use `DistanceSquared` instead of `Distance` for comparisons
- Set `IsActive = false` on objects instead of destroying them frequently

### Organization
- Use Tags to group similar objects
- Create custom components for reusable behaviors
- Keep scenes small and focused
- Use prefab-like patterns by creating GameObject factory methods

### Debugging
- Use `DebugDraw` for visual debugging
- Check `Time.FPS` for performance monitoring
- Use conditional breakpoints in Update() methods

---

## Example: Complete Game Setup

```csharp
using Mono3DGameEngine.Game;
using Mono3DGameEngine.Scene;
using Mono3DGameEngine.Graphics;
using Mono3DGameEngine.Physics;
using Mono3DGameEngine.Core;
using Mono3DGameEngine.Utils;
using Microsoft.Xna.Framework;

public class MyGame : GameBase
{
    protected override void Initialize()
    {
        base.Initialize();
        
        // Set resolution
        Screen.SetResolution(1920, 1080);
        Screen.VSync = true;
        
        // Create scene
        var scene = new GameScene();
        SceneManager.RegisterScene("Game", scene);
        SceneManager.LoadScene("Game");
        scene.Initialize();
    }
}

public class GameScene : Scene
{
    private GameObject player;
    
    public override void Initialize()
    {
        CreateCamera();
        CreatePlayer();
        CreateGround();
        CreateObstacles();
        CreateLighting();
        
        base.Initialize();
    }
    
    private void CreateCamera()
    {
        var camera = new GameObject("Camera");
        camera.Transform.Position = new Vector3(0, 5, 10);
        camera.AddComponent<Camera>();
        camera.AddComponent<FirstPersonCamera>();
        AddGameObject(camera);
    }
    
    private void CreatePlayer()
    {
        player = new GameObject("Player");
        player.Tag = "Player";
        player.Transform.Position = new Vector3(0, 1, 0);
        
        // Rendering
        var renderer = player.AddComponent<PrimitiveRenderer>();
        renderer.Type = PrimitiveRenderer.PrimitiveType.Sphere;
        renderer.Color = Color.Blue;
        
        // Physics
        var rb = player.AddComponent<Rigidbody>();
        rb.UseGravity = true;
        rb.Mass = 1.0f;
        
        var collider = player.AddComponent<SphereCollider>();
        collider.Radius = 0.5f;
        
        AddGameObject(player);
    }
    
    private void CreateGround()
    {
        var ground = new GameObject("Ground");
        ground.Tag = "Ground";
        ground.Transform.Scale = new Vector3(50, 1, 50);
        
        var renderer = ground.AddComponent<PrimitiveRenderer>();
        renderer.Type = PrimitiveRenderer.PrimitiveType.Plane;
        renderer.Color = Color.ForestGreen;
        
        AddGameObject(ground);
    }
    
    private void CreateObstacles()
    {
        for (int i = 0; i < 10; i++)
        {
            var obstacle = new GameObject($"Obstacle_{i}");
            obstacle.Transform.Position = new Vector3(
                RandomUtils.Range(-20f, 20f),
                1,
                RandomUtils.Range(-20f, 20f)
            );
            obstacle.Transform.Scale = Vector3.One * RandomUtils.Range(0.5f, 2f);
            
            var renderer = obstacle.AddComponent<PrimitiveRenderer>();
            renderer.Type = PrimitiveRenderer.PrimitiveType.Cube;
            renderer.Color = RandomUtils.Choose(Color.Red, Color.Orange, Color.Yellow);
            
            AddGameObject(obstacle);
        }
    }
    
    private void CreateLighting()
    {
        var sun = new GameObject("Sun");
        sun.Transform.Rotation = Quaternion.CreateFromYawPitchRoll(
            MathHelper.ToRadians(45),
            MathHelper.ToRadians(-45),
            0
        );
        sun.AddComponent<Mono3DGameEngine.Graphics.DirectionalLight>();
        AddGameObject(sun);
    }
    
    public override void Update(GameTime gameTime)
    {
        // Player control
        if (Input.IsKeyPressed(Keys.Space))
        {
            var rb = player.GetComponent<Rigidbody>();
            rb?.AddImpulse(new Vector3(0, 5, 0));
        }
        
        base.Update(gameTime);
    }
}
```

---

## Next Steps

1. Read the [API Reference](API_REFERENCE.md) for detailed documentation
2. Experiment with different components
3. Create custom components for your game mechanics
4. Explore the example scenes in the project
5. Check out the [README](README.md) for architecture details

Happy game development! 🎮
