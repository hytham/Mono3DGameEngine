# Mono3DGameEngine Architecture

## Project Boundaries

The current dependency boundaries are:

```text
GamePackage.Cli -> GameStudio.Core -> GamePackage
Player -> SDK -> Runtime
Player -> GamePackage
```

- **Runtime** is the core library. It contains the engine systems and keeps the
  existing `Mono3DGameEngine.*` namespaces.
- **SDK** is the application dependency: consumers reference it to receive the
  runtime API without depending on the Player executable.
- **Player** owns the platform host and package launch behavior; it does not
  depend on the authoring CLI or GameStudio Core.
- **GamePackage** reads and writes game archives independently of Runtime.
- **GameStudio Core** owns reusable project creation and validation operations.
  It is separate from the CLI host so future tools can reuse these operations.
- **GamePackage.Cli** is the command-line front end for project authoring,
  validation, and packaging. Its initial contract is described in
  [GAME_STUDIO_CLI.md](GAME_STUDIO_CLI.md), and the package contract remains in
  [GAME_PACKAGE_FORMAT.md](GAME_PACKAGE_FORMAT.md).

```
┌─────────────────────────────────────────────────────────────────┐
│                        MONO3DGAMEENGINE                         │
│                     (Built on MonoGame)                         │
└─────────────────────────────────────────────────────────────────┘
                                 │
                                 ▼
┌─────────────────────────────────────────────────────────────────┐
│                           GameBase                              │
│  - SceneManager                                                 │
│  - ResourceManager                                              │
│  - Graphics Device Manager                                      │
└─────────────────────────────────────────────────────────────────┘
                                 │
                  ┌──────────────┼──────────────┐
                  ▼              ▼              ▼
         ┌────────────┐  ┌────────────┐  ┌────────────┐
         │ Core       │  │ Scene      │  │ Resources  │
         │ Systems    │  │ Manager    │  │ Manager    │
         └────────────┘  └────────────┘  └────────────┘
                │              │              │
    ┌───────────┼───────┐      │              │
    ▼           ▼       ▼      │              │
┌──────┐  ┌────────┐ ┌────┐   │              │
│ Time │  │ Input  │ │Screen  │              │
└──────┘  └────────┘ └────┘   │              │
                                │              │
                                ▼              │
                        ┌────────────┐         │
                        │   Scene    │         │
                        └────────────┘         │
                                │              │
                    ┌───────────┼──────────┐   │
                    ▼           ▼          ▼   │
              ┌──────────┐ ┌──────────┐ ┌──────────┐
              │GameObject│ │GameObject│ │GameObject│
              └──────────┘ └──────────┘ └──────────┘
                    │           │          │
                    └───────────┼──────────┘
                                │
                    ┌───────────┴───────────┐
                    ▼                       ▼
            ┌────────────┐          ┌────────────┐
            │ Transform  │          │Components  │
            └────────────┘          └────────────┘
                                          │
        ┌──────────┬──────────┬───────────┼───────────┬──────────┐
        ▼          ▼          ▼           ▼           ▼          ▼
    ┌──────┐  ┌────────┐  ┌────────┐  ┌──────┐  ┌────────┐  ┌────────┐
    │Camera│  │Renderer│  │Physics │  │Light │  │Audio   │  │Custom  │
    └──────┘  └────────┘  └────────┘  └──────┘  └────────┘  └────────┘
```

## Component Hierarchy

```
Component (Base)
├── Camera
│   └── FirstPersonCamera
├── Renderer
│   ├── MeshRenderer
│   └── PrimitiveRenderer
├── Collider
│   ├── BoxCollider
│   └── SphereCollider
├── Rigidbody
├── Light
│   ├── DirectionalLight
│   ├── PointLight
│   ├── SpotLight
│   └── AmbientLight
└── [Custom Components]
    └── Your game-specific components
```

## Data Flow

```
┌──────────────────────────────────────────────────────────────┐
│                      GAME LOOP                               │
└──────────────────────────────────────────────────────────────┘
                          │
                          ▼
        ┌─────────────────────────────────────┐
        │         UPDATE PHASE                │
        └─────────────────────────────────────┘
                          │
        ┌─────────────────┴─────────────────┐
        │                                   │
        ▼                                   ▼
┌───────────────┐                  ┌───────────────┐
│  Core Update  │                  │ Scene Update  │
│  - Time       │                  │  - GameObjects│
│  - Input      │                  │  - Components │
│  - Screen     │                  │  - Physics    │
└───────────────┘                  └───────────────┘
                                            │
                          ▼
        ┌─────────────────────────────────────┐
        │          DRAW PHASE                 │
        └─────────────────────────────────────┘
                          │
        ┌─────────────────┴─────────────────┐
        │                                   │
        ▼                                   ▼
┌───────────────┐                  ┌───────────────┐
│ Clear Screen  │                  │  Scene Draw   │
└───────────────┘                  │  - Camera     │
                                   │  - Renderers  │
                                   │  - Lighting   │
                                   └───────────────┘
```

## Entity-Component Pattern

```
GameObject "Player"
├── Transform
│   ├── Position: (0, 1, 0)
│   ├── Rotation: (0°, 45°, 0°)
│   └── Scale: (1, 1, 1)
│
├── PrimitiveRenderer
│   ├── Type: Sphere
│   └── Color: Blue
│
├── Rigidbody
│   ├── Mass: 1.0
│   ├── Velocity: (0, 0, 0)
│   └── UseGravity: true
│
├── SphereCollider
│   └── Radius: 0.5
│
└── PlayerController (Custom)
    ├── MoveSpeed: 5.0
    └── JumpForce: 10.0
```

## Scene Graph

```
Scene "MainLevel"
├── Camera GameObject
│   ├── Transform
│   ├── Camera
│   └── FirstPersonCamera
│
├── Player GameObject
│   ├── Transform
│   ├── PrimitiveRenderer
│   ├── Rigidbody
│   └── SphereCollider
│
├── Ground GameObject
│   ├── Transform
│   └── PrimitiveRenderer
│
├── Enemy GameObject (x10)
│   ├── Transform
│   ├── MeshRenderer
│   ├── AIController
│   └── BoxCollider
│
└── Sun GameObject
    ├── Transform
    └── DirectionalLight
```

## Namespace Organization

```
Mono3DGameEngine
├── Core
│   ├── Time.cs
│   ├── Input.cs
│   └── Screen.cs
│
├── Scene
│   ├── SceneManager.cs
│   ├── Scene.cs
│   ├── GameObject.cs
│   ├── Component.cs
│   └── Transform.cs
│
├── Graphics
│   ├── Camera.cs
│   ├── FirstPersonCamera.cs
│   ├── Renderers.cs
│   ├── GeometricPrimitive.cs
│   ├── Lighting.cs
│   └── EngineServices.cs
│
├── Physics
│   └── Physics.cs
│
├── Resources
│   └── ResourceManager.cs
│
├── Utils
│   ├── MathUtils.cs
│   ├── RandomUtils.cs
│   └── DebugDraw.cs
│
└── Game
    └── GameBase.cs
```

## System Dependencies

```
┌─────────────────┐
│   MonoGame      │
│   Framework     │
└────────┬────────┘
         │
         ▼
┌─────────────────┐
│   GameBase      │
└────────┬────────┘
         │
    ┌────┴────┬────────────┬──────────────┐
    ▼         ▼            ▼              ▼
┌────────┐ ┌──────┐  ┌──────────┐  ┌──────────┐
│ Core   │ │Scene │  │ Graphics │  │Resources │
│Systems │ │System│  │  System  │  │  System  │
└────────┘ └───┬──┘  └────┬─────┘  └──────────┘
               │          │
               ▼          ▼
         ┌──────────┐ ┌──────────┐
         │GameObject│ │Components│
         └──────────┘ └──────────┘
               │          │
               └────┬─────┘
                    ▼
              ┌──────────┐
              │ Physics  │
              └──────────┘
```

## Memory Layout

```
┌─────────────────────────────────────────────────────┐
│                   GameBase                          │
│  - Static Core Systems (Time, Input, Screen)        │
│  - SceneManager                                     │
│  - ResourceManager (with cache)                     │
└─────────────────────────────────────────────────────┘
                        │
                        ▼
┌─────────────────────────────────────────────────────┐
│             Current Scene                           │
│  - List<GameObject>                                 │
└─────────────────────────────────────────────────────┘
                        │
                        ▼
┌──────────────┬──────────────┬──────────────┐
│  GameObject  │  GameObject  │  GameObject  │ ...
│  - Transform │  - Transform │  - Transform │
│  - List<     │  - List<     │  - List<     │
│    Component>│    Component>│    Component>│
└──────────────┴──────────────┴──────────────┘
```

## Extension Pattern

```
// Creating a Custom Component

public class PlayerController : Component
{
    public float MoveSpeed = 5.0f;
    
    public override void Initialize()
    {
        // Setup code
    }
    
    public override void Update(GameTime gameTime)
    {
        // Input handling
        if (Input.IsKeyDown(Keys.W))
            Transform.Translate(Transform.Forward * MoveSpeed * Time.DeltaTime);
        
        // Jump
        if (Input.IsKeyPressed(Keys.Space))
        {
            var rb = GetComponent<Rigidbody>();
            rb?.AddImpulse(Vector3.Up * 5f);
        }
    }
}

// Usage
var player = new GameObject("Player");
player.AddComponent<PlayerController>();
```

## Thread Safety

```
Main Thread Only:
├── Update Loop
├── Draw Loop
├── Input Handling
├── Physics Simulation
└── Resource Loading

Currently NOT thread-safe for:
❌ Concurrent GameObject/Component modification
❌ Scene switching during updates
❌ Physics simulation

Future considerations:
💡 Job system for parallel updates
💡 Async resource loading
💡 Multi-threaded physics
```

This architecture provides a solid foundation for 3D game development while remaining flexible and extensible for future enhancements.
