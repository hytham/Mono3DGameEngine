# Mono3DGameEngine API Reference

## Table of Contents
1. [Core Systems](#core-systems)
2. [Scene Management](#scene-management)
3. [Graphics & Rendering](#graphics--rendering)
4. [Physics](#physics)
5. [Utilities](#utilities)

---

## Core Systems

### Time
**Namespace:** `Mono3DGameEngine.Core`

Static class providing time-related functionality.

**Properties:**
- `float DeltaTime` - Time elapsed since last frame in seconds
- `float TotalTime` - Total elapsed game time in seconds
- `int FPS` - Current frames per second
- `float TimeScale` - Time scale multiplier (default: 1.0)

**Example:**
```csharp
// Rotate based on delta time
Transform.Rotate(new Vector3(0, 90, 0) * Time.DeltaTime, Space.World);

// Slow motion effect
Time.TimeScale = 0.5f;
```

---

### Input
**Namespace:** `Mono3DGameEngine.Core`

Static class for centralized input management.

**Properties:**
- `Vector2 MousePosition` - Current mouse position
- `Vector2 MouseDelta` - Mouse movement since last frame
- `int ScrollWheelDelta` - Scroll wheel movement
- `Vector2 LeftThumbStick` - Left gamepad thumbstick
- `Vector2 RightThumbStick` - Right gamepad thumbstick
- `float LeftTrigger` - Left trigger value
- `float RightTrigger` - Right trigger value

**Keyboard Methods:**
- `bool IsKeyDown(Keys key)` - Key is currently held
- `bool IsKeyUp(Keys key)` - Key is currently up
- `bool IsKeyPressed(Keys key)` - Key was just pressed this frame
- `bool IsKeyReleased(Keys key)` - Key was just released this frame

**Mouse Methods:**
- `bool IsLeftMouseDown()` - Left button held
- `bool IsLeftMousePressed()` - Left button just pressed
- `bool IsLeftMouseReleased()` - Left button just released
- `bool IsRightMouseDown()` - Right button held
- `bool IsRightMousePressed()` - Right button just pressed
- `bool IsRightMouseReleased()` - Right button just released
- `bool IsMiddleMouseDown()` - Middle button held

**GamePad Methods:**
- `bool IsButtonDown(Buttons button)` - Button is held
- `bool IsButtonPressed(Buttons button)` - Button just pressed
- `bool IsButtonReleased(Buttons button)` - Button just released

---

### Screen
**Namespace:** `Mono3DGameEngine.Core`

Static class for screen and display information.

**Properties:**
- `int Width` - Screen width in pixels
- `int Height` - Screen height in pixels
- `float AspectRatio` - Width / Height
- `Vector2 Center` - Center point of screen
- `bool IsFullScreen` - Get/Set fullscreen mode
- `bool VSync` - Get/Set vertical sync

**Methods:**
- `void SetResolution(int width, int height)` - Change resolution
- `Vector2 ScreenToNormalized(Vector2 screenPos)` - Convert to 0-1 range
- `Vector2 NormalizedToScreen(Vector2 normalizedPos)` - Convert from 0-1 range

---

## Scene Management

### SceneManager
**Namespace:** `Mono3DGameEngine.Scene`

Manages multiple scenes and transitions.

**Properties:**
- `Scene CurrentScene` - Currently active scene

**Methods:**
- `void RegisterScene(string name, Scene scene)` - Register a scene
- `void LoadScene(string name)` - Load and activate a scene
- `Scene GetScene(string name)` - Get scene by name

---

### Scene
**Namespace:** `Mono3DGameEngine.Scene`

Base class for game scenes.

**Properties:**
- `string Name` - Scene name
- `List<GameObject> GameObjects` - All GameObjects in scene

**Methods:**
- `void AddGameObject(GameObject gameObject)` - Add object to scene
- `void RemoveGameObject(GameObject gameObject)` - Remove object from scene
- `GameObject FindGameObjectWithTag(string tag)` - Find first object with tag
- `List<GameObject> FindGameObjectsWithTag(string tag)` - Find all objects with tag

**Virtual Methods:**
- `void OnEnter()` - Called when scene becomes active
- `void OnExit()` - Called when scene is deactivated
- `void Initialize()` - Initialize scene
- `void LoadContent()` - Load scene content
- `void Update(GameTime gameTime)` - Update scene logic
- `void Draw(GameTime gameTime)` - Render scene

---

### GameObject
**Namespace:** `Mono3DGameEngine.Scene`

Base entity in the game world.

**Properties:**
- `string Name` - GameObject name
- `string Tag` - Tag for grouping/finding objects
- `bool IsActive` - Active state
- `Scene Scene` - Parent scene
- `Transform Transform` - Position, rotation, scale

**Methods:**
- `T AddComponent<T>()` - Add component of type T
- `T GetComponent<T>()` - Get first component of type T
- `List<T> GetComponents<T>()` - Get all components of type T
- `void RemoveComponent(Component component)` - Remove component
- `void Destroy()` - Destroy this GameObject

---

### Transform
**Namespace:** `Mono3DGameEngine.Scene`

Handles position, rotation, and scale.

**Properties:**
- `Vector3 Position` - World position
- `Quaternion Rotation` - Rotation as quaternion
- `Vector3 EulerAngles` - Rotation as euler angles (degrees)
- `Vector3 Scale` - Scale
- `Vector3 Forward` - Forward direction vector
- `Vector3 Right` - Right direction vector
- `Vector3 Up` - Up direction vector
- `Matrix WorldMatrix` - World transformation matrix
- `Transform Parent` - Parent transform

**Methods:**
- `void Translate(Vector3 translation, Space relativeTo = Space.World)`
- `void Rotate(Vector3 eulerAngles, Space relativeTo = Space.World)`
- `void RotateAround(Vector3 point, Vector3 axis, float angle)`
- `void LookAt(Vector3 target, Vector3 up)`
- `void SetParent(Transform parent)`

---

### Component
**Namespace:** `Mono3DGameEngine.Scene`

Base class for GameObject components.

**Properties:**
- `GameObject GameObject` - Parent GameObject
- `Transform Transform` - Shortcut to GameObject.Transform
- `bool IsEnabled` - Enable/disable component

**Virtual Methods:**
- `void Initialize()` - Called when added to GameObject
- `void Update(GameTime gameTime)` - Called every frame
- `void Draw(GameTime gameTime)` - Called every frame for rendering
- `void Destroy()` - Called when removed

---

## Graphics & Rendering

### Camera
**Namespace:** `Mono3DGameEngine.Graphics`

3D perspective camera.

**Properties:**
- `static Camera Main` - Main camera reference
- `float FieldOfView` - FOV in radians
- `float NearPlane` - Near clipping plane
- `float FarPlane` - Far clipping plane
- `Matrix ViewMatrix` - View transformation matrix
- `Matrix ProjectionMatrix` - Projection matrix

**Methods:**
- `Ray ScreenPointToRay(Vector2 screenPoint)` - Convert screen to ray
- `Vector3 ScreenToWorld(Vector3 screenPoint)` - Screen to world space
- `Vector3 WorldToScreen(Vector3 worldPoint)` - World to screen space

---

### FirstPersonCamera
**Namespace:** `Mono3DGameEngine.Graphics`

First-person camera controller.

**Properties:**
- `float MoveSpeed` - Movement speed (default: 5.0)
- `float LookSpeed` - Mouse look sensitivity (default: 0.002)

**Controls:**
- W/A/S/D - Move
- E/Space - Up
- Q/Ctrl - Down
- Right Mouse + Drag - Look

---

### PrimitiveRenderer
**Namespace:** `Mono3DGameEngine.Graphics`

Renders geometric primitives.

**Properties:**
- `PrimitiveType Type` - Shape type (Cube, Sphere, Cylinder, Cone, Plane)
- `Color Color` - Render color
- `bool Wireframe` - Render as wireframe

**Example:**
```csharp
var renderer = gameObject.AddComponent<PrimitiveRenderer>();
renderer.Type = PrimitiveRenderer.PrimitiveType.Sphere;
renderer.Color = Color.Red;
```

---

### MeshRenderer
**Namespace:** `Mono3DGameEngine.Graphics`

Renders 3D models.

**Properties:**
- `Model Model` - 3D model to render
- `Effect Effect` - Custom shader effect
- `Color Color` - Tint color
- `bool CastShadows` - Cast shadows
- `bool ReceiveShadows` - Receive shadows

---

### Lighting

#### DirectionalLight
Directional light (like sun).

**Properties:**
- `Color Color` - Light color
- `float Intensity` - Light intensity
- `Vector3 Direction` - Light direction

#### PointLight
Point light (emits in all directions).

**Properties:**
- `float Range` - Maximum range
- `float Attenuation` - Light falloff

#### SpotLight
Cone-shaped light.

**Properties:**
- `float Range` - Maximum range
- `float SpotAngle` - Cone angle in degrees
- `Vector3 Direction` - Light direction

#### AmbientLight
Uniform ambient lighting.

---

## Physics

### Collider
**Namespace:** `Mono3DGameEngine.Physics`

Base class for colliders.

**Properties:**
- `bool IsTrigger` - Is this a trigger?
- `Vector3 Center` - Center offset

**Methods:**
- `bool Intersects(Collider other)` - Check intersection
- `BoundingBox GetBoundingBox()` - Get bounding box
- `BoundingSphere GetBoundingSphere()` - Get bounding sphere

---

### BoxCollider
Box-shaped collider.

**Properties:**
- `Vector3 Size` - Box dimensions

---

### SphereCollider
Sphere-shaped collider.

**Properties:**
- `float Radius` - Sphere radius

---

### Rigidbody
Physics simulation component.

**Properties:**
- `Vector3 Velocity` - Current velocity
- `Vector3 AngularVelocity` - Rotational velocity
- `float Mass` - Object mass
- `float Drag` - Linear drag
- `float AngularDrag` - Angular drag
- `bool UseGravity` - Apply gravity?
- `bool IsKinematic` - Is kinematic?
- `Vector3 Gravity` - Gravity vector

**Methods:**
- `void AddForce(Vector3 force)` - Apply force
- `void AddImpulse(Vector3 impulse)` - Apply impulse
- `void AddTorque(Vector3 torque)` - Apply torque

**Example:**
```csharp
var rb = gameObject.AddComponent<Rigidbody>();
rb.Mass = 2.0f;
rb.UseGravity = true;
rb.AddForce(new Vector3(0, 10, 0));
```

---

### PhysicsWorld
Manages physics simulation and collisions.

**Methods:**
- `void RegisterCollider(Collider collider)` - Register collider
- `void UnregisterCollider(Collider collider)` - Unregister collider
- `void CheckCollisions()` - Check all collisions
- `bool Raycast(Ray ray, out RaycastHit hit, float maxDistance)` - Cast ray

---

## Utilities

### MathUtils
**Namespace:** `Mono3DGameEngine.Utils`

Math utility functions.

**Methods:**
- `float Lerp(float a, float b, float t)` - Linear interpolation
- `Vector3 Lerp(Vector3 a, Vector3 b, float t)` - Vector lerp
- `float SmoothStep(float a, float b, float t)` - Smooth interpolation
- `float MoveTowards(float current, float target, float maxDelta)`
- `Vector3 MoveTowards(Vector3 current, Vector3 target, float maxDistanceDelta)`
- `float Clamp(float value, float min, float max)`
- `Vector3 Clamp(Vector3 value, Vector3 min, Vector3 max)`
- `float Repeat(float value, float max)` - Wrap value
- `float PingPong(float value, float max)` - Ping-pong between 0 and max
- `float ToRadians(float degrees)`
- `float ToDegrees(float radians)`
- `float Distance(Vector3 a, Vector3 b)`
- `float DistanceSquared(Vector3 a, Vector3 b)`

---

### RandomUtils
**Namespace:** `Mono3DGameEngine.Utils`

Random number generation.

**Properties:**
- `float Value` - Random float between 0-1
- `bool Bool` - Random boolean

**Methods:**
- `void SetSeed(int seed)` - Set random seed
- `int Range(int min, int max)` - Random int
- `float Range(float min, float max)` - Random float
- `T Choose<T>(params T[] items)` - Random element
- `void Shuffle<T>(T[] array)` - Shuffle array

---

### DebugDraw
**Namespace:** `Mono3DGameEngine.Utils`

Debug visualization utilities.

**Methods:**
- `void Initialize(GraphicsDevice graphicsDevice)` - Initialize system
- `void SetFont(SpriteFont font)` - Set debug font
- `void Begin()` - Begin drawing
- `void End()` - End drawing
- `void DrawLine(Vector2 start, Vector2 end, Color color, float thickness = 1f)`
- `void DrawRectangle(Rectangle rect, Color color, float thickness = 1f)`
- `void DrawFilledRectangle(Rectangle rect, Color color)`
- `void DrawText(string text, Vector2 position, Color color)`
- `void DrawFPS(Vector2 position)` - Draw FPS counter

---

### ResourceManager
**Namespace:** `Mono3DGameEngine.Resources`

Asset loading and caching.

**Methods:**
- `T Load<T>(string assetName)` - Load any resource
- `Texture2D LoadTexture(string assetName)` - Load texture
- `Model LoadModel(string assetName)` - Load 3D model
- `Effect LoadEffect(string assetName)` - Load shader
- `void Unload(string assetName, Type type)` - Unload specific resource
- `void UnloadAll()` - Unload all resources
- `bool IsLoaded(string assetName, Type type)` - Check if loaded

---

## Complete Example

```csharp
using Mono3DGameEngine.Game;
using Mono3DGameEngine.Scene;
using Mono3DGameEngine.Graphics;
using Mono3DGameEngine.Physics;
using Mono3DGameEngine.Core;
using Microsoft.Xna.Framework;

public class MyGame : GameBase
{
    protected override void Initialize()
    {
        base.Initialize();
        
        var scene = new MyGameScene();
        SceneManager.RegisterScene("Main", scene);
        SceneManager.LoadScene("Main");
        scene.Initialize();
    }
}

public class MyGameScene : Scene
{
    public override void Initialize()
    {
        // Camera
        var cameraObj = new GameObject("Camera");
        cameraObj.Transform.Position = new Vector3(0, 5, 10);
        cameraObj.AddComponent<Camera>();
        cameraObj.AddComponent<FirstPersonCamera>();
        AddGameObject(cameraObj);
        
        // Player
        var player = new GameObject("Player");
        player.Transform.Position = new Vector3(0, 2, 0);
        var playerRenderer = player.AddComponent<PrimitiveRenderer>();
        playerRenderer.Type = PrimitiveRenderer.PrimitiveType.Sphere;
        playerRenderer.Color = Color.Blue;
        
        var rb = player.AddComponent<Rigidbody>();
        rb.UseGravity = true;
        
        var collider = player.AddComponent<SphereCollider>();
        collider.Radius = 0.5f;
        
        AddGameObject(player);
        
        // Ground
        var ground = new GameObject("Ground");
        ground.Transform.Scale = new Vector3(50, 1, 50);
        var groundRenderer = ground.AddComponent<PrimitiveRenderer>();
        groundRenderer.Type = PrimitiveRenderer.PrimitiveType.Plane;
        groundRenderer.Color = Color.Green;
        AddGameObject(ground);
        
        base.Initialize();
    }
    
    public override void Update(GameTime gameTime)
    {
        // Game logic here
        if (Input.IsKeyPressed(Keys.Space))
        {
            var player = FindGameObjectWithTag("Player");
            var rb = player?.GetComponent<Rigidbody>();
            rb?.AddImpulse(new Vector3(0, 5, 0));
        }
        
        base.Update(gameTime);
    }
}
```
