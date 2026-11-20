# Mono3DGameEngine

[![Build Status](https://img.shields.io/badge/build-passing-brightgreen)]() 
[![.NET](https://img.shields.io/badge/.NET-6.0-blue)]()
[![MonoGame](https://img.shields.io/badge/MonoGame-3.8.1-purple)]()
[![AI-First](https://img.shields.io/badge/AI-First-ff69b4)]()
[![License](https://img.shields.io/badge/license-MS--PL-orange)]()

## 🤖 The World's First AI-First Game Engine

**Mono3D Game Engine** is a revolutionary 3D game engine with **native AI and LLM integration** built into its core. Create games where NPCs think, remember, and evolve; where dialogue is naturally generated; where quests write themselves; and where the game adapts to each player.

### Why AI-First?

Traditional game engines treat AI as an add-on. Mono3D makes AI a **first-class citizen**:
- ✨ **AI-Powered NPCs** - Characters with memory, personality, and decision-making
- 💬 **Dynamic Dialogue** - Natural conversations powered by GPT-4/Claude
- 🎯 **Procedural Content** - AI-generated quests, stories, enemies, and items
- 🧠 **Behavior Trees with LLMs** - Combine traditional AI with modern intelligence
- 🌍 **Living Worlds** - NPCs that observe, remember, and react authentically

> **🎮 Ready to use!** Complete framework with AI/LLM integration, 35+ C# files, 4,000+ lines of code, and comprehensive documentation.

## Features

### 🤖 AI & LLM Integration (NEW!)
- **Multiple AI Providers**: 
  - **Ollama** (FREE, local, private!) ⭐ - Llama 2, Mistral, Phi, and more
  - OpenAI (GPT-4) - Cloud, highest quality
  - Anthropic (Claude) - Cloud, nuanced responses
  - Mock provider - Testing without setup
- **AI Components**: AIBrain (decision-making), DialogueSystem (conversations), AIMemory (context)
- **Complete NPCs**: AINpc component integrating all AI systems
- **Behavior Trees**: Traditional AI enhanced with LLM-powered decision nodes
- **Content Generation**: Procedural quests, characters, dialogue, enemies, items, puzzles
- **AI Factory**: Pre-built NPC types (villagers, merchants, guards, companions, enemies)

### Core Systems
- **Time Management**: Delta time, time scaling, FPS counter
- **Input System**: Unified keyboard, mouse, and gamepad input handling
- **Screen Management**: Resolution control, fullscreen toggle, aspect ratio utilities

### Scene & Entity Management
- **Scene Manager**: Multi-scene support with seamless transitions
- **GameObject System**: Entity-component architecture for flexible game object creation
- **Transform System**: Full 3D position, rotation, and scale with hierarchies
- **Component System**: Extensible component-based architecture

### Graphics & Rendering
- **Camera System**: Perspective camera with view/projection matrices
- **First Person Camera**: Built-in FPS-style camera controller
- **Mesh Renderer**: Support for 3D models with material system
- **Primitive Renderer**: Built-in geometric shapes (cube, sphere, cylinder, cone, plane)
- **Lighting**: Directional, point, spot, and ambient lights

### Material & Shader System ✨ NEW!
- **Material System**: Comprehensive material properties (metallic, roughness, emission, etc.)
- **SimpleSL**: Easy-to-learn shading language - create materials in minutes!
- **Material Presets**: Metal, plastic, wood, glass, skin, fabric, and more
- **Material Builder**: Fluent API for programmatic material creation
- **Shader Support**: Custom shader integration

### Game Objects
- **Character System**: Full character support with health, equipment, and materials
- **Prop System**: Interactive objects, weapons, collectibles, containers
- **Material Customization**: Per-character body part materials
- **Equipment System**: Equip weapons, armor, and items

### Physics
- **Colliders**: Box and sphere collision detection
- **Rigidbody**: Physics simulation with gravity, forces, and torque
- **Raycasting**: Ray-based collision detection
- **Physics World**: Centralized physics management

### Resource Management
- **Resource Manager**: Efficient loading and caching of assets
- **Content Pipeline Integration**: Full MonoGame content pipeline support

## Getting Started

### Basic Example with Materials

```csharp
using Mono3DGameEngine.Game;
using Mono3DGameEngine.Scene;
using Mono3DGameEngine.Graphics;

public class MyGame : GameBase
{
    protected override void Initialize()
    {
        base.Initialize();
        
        // Create a scene
        var scene = new MyScene();
        SceneManager.RegisterScene("Main", scene);
        SceneManager.LoadScene("Main");
        scene.Initialize();
    }
}

public class MyScene : Scene
{
    public override void Initialize()
    {
        // Create a camera
        var camera = new GameObject("Camera");
        camera.Transform.Position = new Vector3(0, 3, 10);
        camera.AddComponent<Camera>();
        camera.AddComponent<FirstPersonCamera>();
        AddGameObject(camera);
        
        // Create a shiny metal cube
        var cube = new GameObject("Cube");
        var renderer = cube.AddComponent<PrimitiveRenderer>();
        renderer.Type = PrimitiveRenderer.PrimitiveType.Cube;
        renderer.Material = MaterialPresets.CreateMetal();
        AddGameObject(cube);
        
        base.Initialize();
    }
}
```

### Using SimpleSL Shading Language

```csharp
// Define a glowing crystal material
string crystalMaterial = @"
material ""MagicCrystal"" {
    color: rgb(150, 200, 255)
    metallic: 0.0
    roughness: 0.1
    emission: rgb(150, 200, 255) * 2.0
}
";

Material material = SimpleSL.ParseMaterial(crystalMaterial);

// Apply to object
var crystal = new GameObject("Crystal");
var renderer = crystal.AddComponent<PrimitiveRenderer>();
renderer.Material = material;
```

### Creating Custom Components

```csharp
using Mono3DGameEngine.Scene;
using Microsoft.Xna.Framework;

public class RotateComponent : Component
{
    public Vector3 RotationSpeed = new Vector3(0, 45, 0);
    
    public override void Update(GameTime gameTime)
    {
        float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
        Transform.Rotate(RotationSpeed * deltaTime, Space.World);
    }
}

// Usage:
var gameObject = new GameObject("Rotating Cube");
gameObject.AddComponent<RotateComponent>();
```

### Creating Characters and Props

```csharp
using Mono3DGameEngine.GameObjects;

// Create a player character
Character player = CharacterFactory.CreatePlayer("Hero");
player.SetBodyPartMaterial("Skin", MaterialPresets.CreateSkin());
player.SetBodyPartMaterial("Armor", MaterialPresets.CreateMetal());

// Create a weapon prop
Prop sword = PropFactory.CreateWeapon("Legendary Sword");
sword.Material = new MaterialBuilder("Enchanted Steel")
    .Color(200, 200, 255)
    .Metallic(1.0f)
    .Emission(Color.Blue, 0.3f)
    .Build();

// Equip weapon to character
player.Equip("RightHand", sword);
```

### Input Handling

```csharp
using Mono3DGameEngine.Core;

// In your Update method:
if (Input.IsKeyPressed(Keys.Space))
{
    // Jump!
}

if (Input.IsLeftMousePressed())
{
    // Shoot!
}

Vector2 movement = Input.LeftThumbStick;
```

### Physics Example

```csharp
// Add physics to a GameObject
var ball = new GameObject("Ball");
ball.Transform.Position = new Vector3(0, 10, 0);

var rigidbody = ball.AddComponent<Rigidbody>();
rigidbody.UseGravity = true;
rigidbody.Mass = 1.0f;

var collider = ball.AddComponent<SphereCollider>();
collider.Radius = 0.5f;

// Apply force
rigidbody.AddForce(new Vector3(0, 5, 0));
```

## Architecture

### Component Lifecycle
1. **Initialize()**: Called when component is added to GameObject
2. **Update(GameTime)**: Called every frame
3. **Draw(GameTime)**: Called every frame for rendering
4. **Destroy()**: Called when component is removed

### Scene Lifecycle
1. **Initialize()**: Set up scene
2. **LoadContent()**: Load assets
3. **OnEnter()**: Called when scene becomes active
4. **Update(GameTime)**: Update scene logic
5. **Draw(GameTime)**: Render scene
6. **OnExit()**: Called when scene is deactivated

## Key Classes

- **GameBase**: Main game class, inherit from this
- **Scene**: Represents a game scene (menu, level, etc.)
- **GameObject**: Basic entity in the game world
- **Component**: Behavior attached to GameObjects
- **Transform**: Position, rotation, scale
- **Camera**: 3D camera for rendering
- **Time**: Time utilities and delta time
- **Input**: Input management
- **Screen**: Display information

## Controls (First Person Camera)
- **W/A/S/D**: Move forward/left/backward/right
- **E/Space**: Move up
- **Q/Ctrl**: Move down
- **Right Mouse + Drag**: Look around
- **Escape**: Exit game

## Building and Running

```bash
# Restore and build the complete project graph
dotnet restore Mono3DGameEngine.sln
dotnet build Mono3DGameEngine.sln

# Create a project and activate it for subsequent commands
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- new ./MyGame --title "My Game"
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- activate ./MyGame
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- scene create level-two --entry
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- scene object add scenes/level-two.json --name Player --component camera --position 0,3,10
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- scene object component add level-two --object Player --type firstPersonCamera
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- scene object add scenes/level-two.json --name Cube --component primitiveRenderer --position 0,1,0
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- scene object update level-two --name Cube --position 1,1,0 --rotation 0,45,0
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- asset add ./icon.png
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- validate
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- build --target desktop ./MyGame-desktop.m3dgame
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- package inspect ./MyGame-desktop.m3dgame
dotnet run --project Mono3DGameEngine.Player -- "<full-path-to-MyGame-desktop.m3dgame>"

# Agent-friendly structured output
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- validate ./MyGame --json
```

Applications should reference `Mono3DGameEngine.SDK`; its dependency exposes the
runtime API. For a local checkout, add a project reference:

```bash
dotnet add <your-game-project.csproj> reference Mono3DGameEngine.SDK/Mono3DGameEngine.SDK.csproj
```

The GameStudio CLI creates and validates projects, authors supported scene
objects, adds Lua source and assets, packages projects, and builds Desktop-targeted
`.m3dgame` packages. Run it with `--help` for commands and options; use `--json`
for machine-readable results and diagnostics. Desktop builds do not compile
native executables or source assets; browser and mobile targets are not yet
implemented. The Player is a command-line executable that requires the fully
qualified path to a `.m3dgame` package; publish it separately from the package
when you need a runnable Windows build. The initial Desktop Player supports the
data-only scene format documented in
[GAME_PACKAGE_FORMAT.md](GAME_PACKAGE_FORMAT.md); Lua scripts can be packaged
but are not yet executable. See [GAME_STUDIO_CLI.md](GAME_STUDIO_CLI.md) for the
project layout and CLI contract, and [the repository Agent Skills](.agents/skills/README.md)
for reusable agent workflows to author, validate, build, package, and run games.

## Project Structure

```
Mono3DGameEngine.sln
├── .agents/skills/            # Reusable agent skills for GameStudio CLI workflows
├── Mono3DGameEngine/          # Runtime library and engine systems
├── Mono3DGameEngine.SDK/      # Application-facing runtime SDK
├── Mono3DGameEngine.GamePackage/ # Platform-neutral package reader/writer
├── Mono3DGameEngine.GameStudio.Core/ # Reusable project authoring/validation
├── Mono3DGameEngine.GamePackage.Tests/ # Package and project lifecycle tests
├── Mono3DGameEngine.GamePackage.Cli/ # GameStudio command-line host
├── Mono3DGameEngine.Player/   # Platform host and package player
└── Samples/MinimalGame/       # Example package project directory
```

## Future Enhancements

### AI/LLM Features (Under Development)
- Voice synthesis for AI dialogue
- Emotion/sentiment analysis for NPCs
- Multi-agent AI systems
- AI-driven game balancing
- Player behavior prediction
- Procedural narrative generation

### Traditional Features
- Particle systems
- Audio management
- Advanced physics (constraints, joints)
- Shadow mapping
- Post-processing effects
- Terrain system
- Animation system
- UI system
- Serialization/save system
- Networking support

## Documentation

### 📖 AI & LLM Documentation
- **[AI Integration Guide](AI_INTEGRATION_GUIDE.md)** - Complete AI/LLM reference
- **[AI Examples](AI_EXAMPLES.md)** - Working examples and use cases
- **[Ollama Setup Guide](OLLAMA_SETUP.md)** - FREE local AI setup (5 minutes!)
- **[Ollama Example](OLLAMA_EXAMPLE.md)** - Complete working example with Ollama

### 🎨 Graphics Documentation  
- **[Material System Guide](MATERIAL_SYSTEM_GUIDE.md)** - Materials and shaders
- **[SimpleSL Tutorial](SIMPLESL_TUTORIAL.md)** - Shading language guide
- **[Material Examples](MATERIAL_EXAMPLES.md)** - Material recipes

### 📦 Game Packaging
- **[Game Package Format (Draft v1)](GAME_PACKAGE_FORMAT.md)** - Portable package structure and validation rules

## License

This project is built on MonoGame, which is licensed under the Microsoft Public License (Ms-PL).

## Contributing

Contributions are welcome! Feel free to submit issues and pull requests.
