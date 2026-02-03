# Plugin System Quick Reference

## Quick Start

### 1. Create a Plugin

```csharp
using Mono3DGameEngine.Plugins;

[Plugin("my-plugin", "My Plugin")]
public class MyPlugin : Plugin
{
    protected override PluginMetadata CreateMetadata()
    {
        return new PluginMetadata
        {
            Id = "my-plugin",
            Name = "My Plugin",
            Version = new Version(1, 0, 0),
            Author = "Your Name"
        };
    }

    public override void OnLoad(PluginContext context)
    {
        context.LogInfo("Plugin loaded!");
    }

    public override void OnUpdate(PluginContext context, float deltaTime)
    {
        // Per-frame logic
    }
}
```

### 2. Load and Use Plugins

```csharp
using Mono3DGameEngine.Plugins;

// In your game class
PluginManager pluginManager = new PluginManager();

// Load plugins manually
pluginManager.LoadPlugin(typeof(MyPlugin));

// Or discover from assemblies
pluginManager.DiscoverAndLoadPlugins("./Plugins", "*.dll");

// Initialize all plugins
pluginManager.InitializePlugins();

// In your game's Update method
pluginManager.UpdatePlugins(deltaTime);

// When shutting down
pluginManager.UnloadAllPlugins();
```

## Common Use Cases

### Register a Service

```csharp
public override void OnLoad(PluginContext context)
{
    context.RegisterService("MyService", this);
}
```

### Use Another Plugin's Service

```csharp
public override void OnInitialize(PluginContext context)
{
    var service = context.GetService<OtherPlugin>("ServiceName");
    if (service != null)
    {
        service.DoSomething();
    }
}
```

### Send/Receive Events

```csharp
// Send event
var evt = new PluginEvent("MyEvent", Metadata.Id);
evt.SetData("Key", "Value");
context.BroadcastEvent(evt);

// Receive event
context.Subscribe(evt =>
{
    if (evt.EventType == "MyEvent")
    {
        var value = evt.GetData<string>("Key");
    }
});
```

### Declare Dependencies

```csharp
protected override PluginMetadata CreateMetadata()
{
    return new PluginMetadata
    {
        Id = "my-plugin",
        Dependencies = { "required-plugin" },
        OptionalDependencies = { "optional-plugin" }
    };
}
```

## Plugin Lifecycle

```
OnLoad → OnInitialize → OnUpdate (every frame) → OnUnload
```

- **OnLoad**: Register services, load config
- **OnInitialize**: Get dependencies, subscribe to events
- **OnUpdate**: Per-frame logic
- **OnUnload**: Cleanup resources

## Available Example Plugins

1. **FPSCounterPlugin**: Tracks and displays FPS
2. **DebugDrawPlugin**: Debug rendering utilities
3. **ScreenshotPlugin**: Capture screenshots
4. **PerformanceMonitorPlugin**: Monitor performance (depends on FPS Counter)
5. **HotReloadPlugin**: Auto-reload assets on file change
6. **ConsoleCommandsPlugin**: In-game console with commands

## Full Documentation

See [PLUGIN_SYSTEM_GUIDE.md](PLUGIN_SYSTEM_GUIDE.md) for complete documentation.
