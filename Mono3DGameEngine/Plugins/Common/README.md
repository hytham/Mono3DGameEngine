# Common Plugins

This directory contains all the built-in plugins for the Mono3D Game Engine. Each plugin is in its own file for easy management, distribution, and customization.

## Plugin List

### Utility Plugins

1. **FPSCounterPlugin.cs** (2.1K)
   - Tracks and displays frames per second
   - Updates FPS every 0.5 seconds
   - Exposes FPS data via shared data system

2. **DebugDrawPlugin.cs** (2.6K)
   - Debug drawing utilities for development
   - Draw lines, boxes, and other primitives
   - Enable/disable via configuration

3. **ScreenshotPlugin.cs** (2.1K)
   - Capture screenshots during gameplay
   - Auto-generates timestamped filenames
   - Saves to Screenshots/ directory

4. **PerformanceMonitorPlugin.cs** (2.2K)
   - Monitors game performance metrics
   - Depends on FPS Counter plugin
   - Logs warnings for low FPS

5. **HotReloadPlugin.cs** (2.4K)
   - Watches Content/ directory for file changes
   - Broadcasts asset reload events
   - Enables live asset updates during development

6. **ConsoleCommandsPlugin.cs** (3.0K)
   - In-game console with custom commands
   - Built-in commands: help, clear, plugins
   - Extensible command system

### Content Creation Plugins

7. **ProceduralGeometryPlugin.cs** (16K)
   - Real-time mesh deformation system
   - 8 effect types: Wave, Twist, Bend, Inflate, Noise, Ripple, Pulse, Explode
   - Helper classes: EffectType, DeformationEffect, GeometryManipulator
   - Perfect for water, cloth, explosions, and dynamic effects

8. **AudioPlayerPlugin.cs** (17K)
   - Comprehensive audio system
   - 2D and 3D sound effects with spatial audio
   - Music playback with crossfading
   - Volume control and audio channels
   - Helper classes: AudioChannel, AudioSettings
   - Distance-based attenuation

9. **VideoPlayerPlugin.cs** (19K)
   - Video playback for cutscenes and in-game videos
   - Playlist support with shuffle
   - SRT subtitle parsing
   - Texture-based rendering
   - Helper classes: VideoPlayerData, VideoPlaylistItem, Subtitle, VideoInfo, VideoSettings

10. **UISystemPlugin.cs** (29K)
    - HTML/CSS-based UI system
    - Parse and render HTML UI elements
    - CSS styling with cascading rules
    - Event handling: onclick, onmouseover, onmouseout
    - Layout engine with flow and absolute positioning
    - Helper classes: UIDocument, UIElement, UIStyle
    - Supports: div, button, label, input elements

11. **NetworkPlugin.cs** (21K)
    - TCP/IP networking for multiplayer games
    - Server and client modes
    - Message broadcasting and targeted sending
    - Data synchronization across clients
    - Player management
    - Built-in chat system
    - Helper classes: NetworkClient, NetworkMessage

## Usage

All plugins use the `Mono3DGameEngine.Plugins.Common` namespace. To use a plugin in your game:

```csharp
using Mono3DGameEngine.Plugins;
using Mono3DGameEngine.Plugins.Common;

// Load plugins
var pluginManager = new PluginManager();
pluginManager.LoadPlugin(new FPSCounterPlugin());
pluginManager.LoadPlugin(new AudioPlayerPlugin());
pluginManager.LoadPlugin(new NetworkPlugin());

// Initialize plugins
pluginManager.Initialize(pluginContext);

// Get plugin services
var audio = pluginManager.GetService<AudioPlayerPlugin>("AudioPlayer");
var network = pluginManager.GetService<NetworkPlugin>("Network");

// Use plugin features
audio.PlaySound("explosion");
network.StartServer(7777);
```

## Documentation

Each plugin has comprehensive documentation:
- PLUGIN_SYSTEM_GUIDE.md - Overall plugin architecture
- PROCEDURAL_GEOMETRY_EXAMPLES.md - Geometry manipulation guide
- AUDIO_PLAYER_GUIDE.md - Audio system documentation
- VIDEO_PLAYER_GUIDE.md - Video playback guide
- UI_SYSTEM_GUIDE.md - HTML/CSS UI documentation
- NETWORK_PLUGIN_GUIDE.md - Multiplayer networking guide

## Plugin Dependencies

Some plugins depend on others:
- **PerformanceMonitorPlugin** requires **FPSCounterPlugin**

All other plugins are independent and can be loaded individually.

## Customization

Each plugin file is self-contained and can be:
- Modified to suit your needs
- Removed if not needed
- Distributed separately
- Used as examples for creating custom plugins

## Total Size

Total plugin code: ~136K (11 files)
- Utility plugins: ~17K (6 files)
- Content plugins: ~119K (5 files)

## License

Part of Mono3D Game Engine
