# Plugin System Guide

## Table of Contents
1. [Overview](#overview)
2. [Plugin Architecture](#plugin-architecture)
3. [Creating a Plugin](#creating-a-plugin)
4. [Plugin Lifecycle](#plugin-lifecycle)
5. [Plugin Context API](#plugin-context-api)
6. [Service Registration](#service-registration)
7. [Event System](#event-system)
8. [Dependencies](#dependencies)
9. [Example Plugins](#example-plugins)
10. [Best Practices](#best-practices)
11. [Advanced Topics](#advanced-topics)

## Overview

The Mono3D Game Engine plugin system provides a powerful, flexible way to extend the engine's functionality without modifying the core codebase. Plugins can add new features, integrate third-party services, create custom tools, and modify engine behavior.

### Key Features

- **Hot Loading/Unloading**: Load and unload plugins at runtime
- **Dependency Management**: Automatic resolution of plugin dependencies
- **Service Registration**: Share functionality between plugins
- **Event System**: Inter-plugin communication via events
- **Lifecycle Hooks**: Control initialization, updates, and cleanup
- **Metadata System**: Version checking and plugin discovery
- **Priority System**: Control plugin update order

## Plugin Architecture

### Core Components

1. **IPlugin Interface**: Contract that all plugins must implement
2. **Plugin Base Class**: Convenient base class with default implementations
3. **PluginManager**: Manages plugin loading, initialization, and lifecycle
4. **PluginContext**: API surface for plugins to interact with the engine
5. **PluginMetadata**: Describes plugin information, dependencies, and requirements

### Plugin States

```
Unloaded → Loaded → Initialized → Running → Unloaded
```

- **Unloaded**: Plugin not loaded or has been unloaded
- **Loaded**: Assembly loaded, OnLoad() called
- **Initialized**: OnInitialize() called, ready to run
- **Running**: OnUpdate() being called each frame
- **Error**: Plugin encountered an error

## Creating a Plugin

### Basic Plugin Structure

```csharp
using Mono3DGameEngine.Plugins;
using System;

[Plugin("my-plugin", "My Awesome Plugin")]
public class MyPlugin : Plugin
{
    protected override PluginMetadata CreateMetadata()
    {
        return new PluginMetadata
        {
            Id = "my-plugin",
            Name = "My Awesome Plugin",
            Version = new Version(1, 0, 0),
            Author = "Your Name",
            Description = "Does awesome things",
            MinEngineVersion = new Version(1, 0, 0),
            Tags = { "Custom", "Feature" }
        };
    }

    public override void OnLoad(PluginContext context)
    {
        context.LogInfo("My plugin is loading!");
    }

    public override void OnInitialize(PluginContext context)
    {
        context.LogInfo("My plugin is initialized!");
    }

    public override void OnUpdate(PluginContext context, float deltaTime)
    {
        // Called every frame
    }

    public override void OnUnload(PluginContext context)
    {
        context.LogInfo("My plugin is unloading!");
    }
}
```

### Plugin Metadata

```csharp
var metadata = new PluginMetadata
{
    Id = "unique-plugin-id",           // Unique identifier
    Name = "Display Name",             // Human-readable name
    Version = new Version(1, 0, 0),    // Semantic versioning
    Author = "Author Name",             // Creator
    Description = "What it does",       // Brief description
    MinEngineVersion = new Version(1, 0, 0), // Minimum engine version
    Dependencies = { "other-plugin" },  // Required plugins
    OptionalDependencies = { "optional-plugin" }, // Optional plugins
    Priority = 100,                     // Update order (higher = first)
    Tags = { "Tag1", "Tag2" }          // Categories/keywords
};
```

## Plugin Lifecycle

### 1. OnLoad

Called when the plugin assembly is first loaded. Use this for:
- Resource allocation
- Service registration
- Initial configuration

```csharp
public override void OnLoad(PluginContext context)
{
    // Register services
    context.RegisterService("MyService", this);
    
    // Load configuration
    LoadConfig(context);
    
    context.LogInfo("Plugin loaded");
}
```

### 2. OnInitialize

Called after all plugins are loaded, before the first update. Use this for:
- Dependency resolution
- Cross-plugin setup
- Subscribing to events

```csharp
public override void OnInitialize(PluginContext context)
{
    // Get dependent services
    otherPlugin = context.GetService<OtherPlugin>("OtherService");
    
    // Subscribe to events
    context.Subscribe(OnPluginEvent);
    
    // Initialize state
    InitializeState();
}
```

### 3. OnUpdate

Called every frame while the plugin is active. Use this for:
- Per-frame logic
- State updates
- Processing

```csharp
public override void OnUpdate(PluginContext context, float deltaTime)
{
    // Update plugin state
    UpdateState(deltaTime);
    
    // Process data
    ProcessData();
}
```

### 4. OnUnload

Called when the plugin is being unloaded. Use this for:
- Resource cleanup
- Service unregistration
- Saving state

```csharp
public override void OnUnload(PluginContext context)
{
    // Unregister services
    context.UnregisterService("MyService");
    
    // Clean up resources
    CleanupResources();
    
    context.LogInfo("Plugin unloaded");
}
```

### 5. OnReload (Optional)

Called when the plugin is being hot-reloaded:

```csharp
public override void OnReload(PluginContext context)
{
    // Save state before reload
    var state = GetState();
    context.SetSharedData("MyPluginState", state);
    
    // Standard unload
    OnUnload(context);
}
```

## Plugin Context API

The `PluginContext` provides the interface for plugins to interact with the engine and other plugins.

### Service Management

```csharp
// Register a service
context.RegisterService("ServiceName", serviceInstance);

// Get a service
var service = context.GetService<MyService>("ServiceName");

// Unregister a service
context.UnregisterService("ServiceName");

// Check if service exists
if (context.HasService("ServiceName"))
{
    // Service is available
}
```

### Shared Data

```csharp
// Set shared data
context.SetSharedData("Key", value);

// Get shared data
var value = context.GetSharedData<MyType>("Key");

// Remove shared data
context.RemoveSharedData("Key");
```

### Event System

```csharp
// Subscribe to events
context.Subscribe(OnMyEvent);

// Broadcast an event
var evt = new PluginEvent("MyEventType", "my-plugin");
evt.SetData("Key", "Value");
context.BroadcastEvent(evt);

// Event handler
private void OnMyEvent(PluginEvent evt)
{
    if (evt.EventType == "MyEventType")
    {
        var value = evt.GetData<string>("Key");
        // Handle event
    }
}
```

### Logging

```csharp
// Log levels
context.LogInfo("Information message");
context.LogWarning("Warning message");
context.LogError("Error message");
```

## Service Registration

Services allow plugins to expose functionality to other plugins:

### Creating a Service

```csharp
public interface IMyService
{
    void DoSomething();
    int GetValue();
}

[Plugin("my-service", "My Service")]
public class MyServicePlugin : Plugin, IMyService
{
    public override void OnLoad(PluginContext context)
    {
        context.RegisterService("MyService", this);
    }

    public void DoSomething()
    {
        // Implementation
    }

    public int GetValue()
    {
        return 42;
    }
}
```

### Using a Service

```csharp
public override void OnInitialize(PluginContext context)
{
    var service = context.GetService<IMyService>("MyService");
    if (service != null)
    {
        service.DoSomething();
        int value = service.GetValue();
    }
}
```

## Event System

### Standard Event Types

```csharp
public static class PluginEventTypes
{
    public const string PluginLoaded = "PluginLoaded";
    public const string PluginUnloaded = "PluginUnloaded";
    public const string ConfigChanged = "ConfigChanged";
    public const string SceneLoaded = "SceneLoaded";
    public const string SceneUnloaded = "SceneUnloaded";
}
```

### Creating Custom Events

```csharp
// Create and broadcast
var evt = new PluginEvent("CustomEvent", Metadata.Id);
evt.SetData("Message", "Hello, World!");
evt.SetData("Value", 123);
evt.SetData("Position", new Vector3(1, 2, 3));
context.BroadcastEvent(evt);

// Handle
context.Subscribe(evt =>
{
    if (evt.EventType == "CustomEvent")
    {
        var message = evt.GetData<string>("Message");
        var value = evt.GetData<int>("Value");
        var pos = evt.GetData<Vector3>("Position");
    }
});
```

## Dependencies

### Declaring Dependencies

```csharp
protected override PluginMetadata CreateMetadata()
{
    return new PluginMetadata
    {
        Id = "dependent-plugin",
        Name = "Dependent Plugin",
        Version = new Version(1, 0, 0),
        
        // Required dependencies
        Dependencies = { "required-plugin-1", "required-plugin-2" },
        
        // Optional dependencies
        OptionalDependencies = { "optional-plugin" }
    };
}
```

### Using Dependencies

```csharp
public override void OnInitialize(PluginContext context)
{
    // Required dependency (guaranteed to exist)
    requiredPlugin = context.GetService<RequiredPlugin>("RequiredService");
    
    // Optional dependency (may be null)
    optionalPlugin = context.GetService<OptionalPlugin>("OptionalService");
    if (optionalPlugin != null)
    {
        // Use optional functionality
    }
}
```

### Dependency Resolution

The PluginManager automatically:
- Resolves dependency order using topological sort
- Initializes plugins in dependency order
- Detects circular dependencies
- Handles missing required dependencies

## Example Plugins

### FPS Counter Plugin

```csharp
[Plugin("fps-counter", "FPS Counter")]
public class FPSCounterPlugin : Plugin
{
    private int frameCount;
    private float elapsedTime;
    private float fps;

    public override void OnUpdate(PluginContext context, float deltaTime)
    {
        frameCount++;
        elapsedTime += deltaTime;

        if (elapsedTime >= 0.5f)
        {
            fps = frameCount / elapsedTime;
            context.SetSharedData("CurrentFPS", fps);
            frameCount = 0;
            elapsedTime = 0f;
        }
    }

    public float GetCurrentFPS() => fps;
}
```

### Debug Draw Plugin

```csharp
[Plugin("debug-draw", "Debug Drawing")]
public class DebugDrawPlugin : Plugin
{
    public override void OnLoad(PluginContext context)
    {
        context.RegisterService("DebugDraw", this);
    }

    public void DrawLine(Vector3 start, Vector3 end, Color color)
    {
        // Draw line implementation
    }

    public void DrawBox(BoundingBox box, Color color)
    {
        // Draw box implementation
    }
}
```

### Performance Monitor (With Dependencies)

```csharp
[Plugin("performance-monitor", "Performance Monitor")]
public class PerformanceMonitorPlugin : Plugin
{
    private FPSCounterPlugin fpsCounter;

    protected override PluginMetadata CreateMetadata()
    {
        return new PluginMetadata
        {
            Id = "performance-monitor",
            Dependencies = { "fps-counter" } // Requires FPS Counter
        };
    }

    public override void OnInitialize(PluginContext context)
    {
        fpsCounter = context.GetService<FPSCounterPlugin>("FPSCounter");
    }

    public override void OnUpdate(PluginContext context, float deltaTime)
    {
        float fps = fpsCounter.GetCurrentFPS();
        if (fps < 30f)
        {
            context.LogWarning($"Low FPS: {fps:F1}");
        }
    }
}
```

## Best Practices

### 1. Use Descriptive IDs and Names

```csharp
// Good
Id = "fps-counter"
Name = "FPS Counter"

// Bad
Id = "plugin1"
Name = "P1"
```

### 2. Semantic Versioning

Follow semantic versioning (MAJOR.MINOR.PATCH):
- MAJOR: Breaking changes
- MINOR: New features (backward compatible)
- PATCH: Bug fixes

```csharp
Version = new Version(1, 2, 3)
```

### 3. Proper Resource Cleanup

Always clean up resources in OnUnload:

```csharp
public override void OnUnload(PluginContext context)
{
    // Unregister services
    context.UnregisterService("MyService");
    
    // Dispose resources
    texture?.Dispose();
    soundEffect?.Dispose();
    
    // Unsubscribe from events
    // (handled automatically by PluginContext)
}
```

### 4. Error Handling

Handle errors gracefully:

```csharp
public override void OnInitialize(PluginContext context)
{
    try
    {
        LoadConfiguration();
    }
    catch (Exception ex)
    {
        context.LogError($"Failed to load config: {ex.Message}");
        // Use default configuration
        UseDefaultConfig();
    }
}
```

### 5. Null Checks for Services

Always check if services exist:

```csharp
var service = context.GetService<MyService>("MyService");
if (service != null)
{
    service.DoSomething();
}
else
{
    context.LogWarning("MyService not available");
    // Fallback behavior
}
```

### 6. Event Naming Conventions

Use descriptive event names:

```csharp
// Good
"AssetReloaded"
"PlayerSpawned"
"ConfigChanged"

// Bad
"Event1"
"Update"
"Thing"
```

### 7. Minimal Update Logic

Keep OnUpdate() lightweight:

```csharp
public override void OnUpdate(PluginContext context, float deltaTime)
{
    // Only process if needed
    if (!isEnabled) return;
    
    // Batch operations
    if (ShouldProcess())
    {
        ProcessBatch();
    }
}
```

## Advanced Topics

### Plugin Discovery

Load plugins from assemblies:

```csharp
var manager = new PluginManager();

// Load single plugin
manager.LoadPlugin(typeof(MyPlugin));

// Discover and load all plugins from assemblies
manager.DiscoverAndLoadPlugins(
    "/path/to/plugins",
    "*.dll",
    SearchOption.AllDirectories
);
```

### Plugin Priority

Control update order:

```csharp
protected override PluginMetadata CreateMetadata()
{
    return new PluginMetadata
    {
        // Higher priority = updates first
        Priority = 1000  // Default is 100
    };
}
```

### Hot Reloading

Implement hot reloading:

```csharp
public override void OnReload(PluginContext context)
{
    // Save state
    var state = new
    {
        Counter = this.counter,
        Data = this.data
    };
    context.SetSharedData($"{Metadata.Id}_State", state);
    
    // Cleanup
    OnUnload(context);
}

public override void OnLoad(PluginContext context)
{
    // Restore state
    var state = context.GetSharedData<dynamic>($"{Metadata.Id}_State");
    if (state != null)
    {
        this.counter = state.Counter;
        this.data = state.Data;
        context.RemoveSharedData($"{Metadata.Id}_State");
    }
}
```

### Conditional Features

Enable features based on dependencies:

```csharp
public override void OnInitialize(PluginContext context)
{
    // Check for optional plugin
    var physicsPlugin = context.GetService<PhysicsPlugin>("Physics");
    if (physicsPlugin != null)
    {
        EnablePhysicsIntegration(physicsPlugin);
        context.LogInfo("Physics integration enabled");
    }
    
    var aiPlugin = context.GetService<AIPlugin>("AI");
    if (aiPlugin != null)
    {
        EnableAIFeatures(aiPlugin);
        context.LogInfo("AI features enabled");
    }
}
```

### Plugin Configuration

Using shared data for configuration:

```csharp
public override void OnLoad(PluginContext context)
{
    // Load from shared config
    var config = context.GetSharedData<PluginConfig>("GlobalConfig");
    if (config != null)
    {
        ApplyConfig(config);
    }
}

public void UpdateConfig(PluginContext context, PluginConfig config)
{
    ApplyConfig(config);
    
    // Notify other plugins
    var evt = new PluginEvent(PluginEventTypes.ConfigChanged, Metadata.Id);
    evt.SetData("Config", config);
    context.BroadcastEvent(evt);
}
```

### Inter-Plugin Communication

Use events for loose coupling:

```csharp
// Publisher plugin
var evt = new PluginEvent("DataUpdated", Metadata.Id);
evt.SetData("NewData", myData);
context.BroadcastEvent(evt);

// Subscriber plugin
context.Subscribe(evt =>
{
    if (evt.EventType == "DataUpdated" && evt.SourcePluginId == "publisher-id")
    {
        var data = evt.GetData<MyData>("NewData");
        ProcessData(data);
    }
});
```

### Plugin Statistics

Get plugin information:

```csharp
var manager = new PluginManager();

// Get all loaded plugins
var plugins = manager.GetAllPlugins();

// Get plugin count
int count = manager.PluginCount;

// Get specific plugin
var plugin = manager.GetPlugin("plugin-id");
if (plugin != null)
{
    Console.WriteLine($"State: {plugin.State}");
    Console.WriteLine($"Version: {plugin.Metadata.Version}");
}
```

### Error Recovery

Handle plugin errors:

```csharp
var manager = new PluginManager();
manager.LoadPlugin(typeof(MyPlugin));

try
{
    manager.InitializePlugins();
}
catch (Exception ex)
{
    Console.WriteLine($"Failed to initialize plugins: {ex.Message}");
    
    // Check for error state
    var errorPlugins = manager.GetAllPlugins()
        .Where(p => p.State == PluginState.Error);
    
    foreach (var plugin in errorPlugins)
    {
        Console.WriteLine($"Plugin {plugin.Metadata.Name} is in error state");
        manager.UnloadPlugin(plugin.Metadata.Id);
    }
}
```

## Complete Example: Custom Tool Plugin

```csharp
using Mono3DGameEngine.Plugins;
using System;
using System.Collections.Generic;

[Plugin("asset-browser", "Asset Browser")]
public class AssetBrowserPlugin : Plugin
{
    private Dictionary<string, AssetInfo> assets;
    private HotReloadPlugin hotReload;

    protected override PluginMetadata CreateMetadata()
    {
        return new PluginMetadata
        {
            Id = "asset-browser",
            Name = "Asset Browser",
            Version = new Version(1, 0, 0),
            Author = "Tool Developer",
            Description = "Browse and manage game assets",
            MinEngineVersion = new Version(1, 0, 0),
            OptionalDependencies = { "hot-reload" },
            Priority = 50,
            Tags = { "Tools", "Assets", "Editor" }
        };
    }

    public override void OnLoad(PluginContext context)
    {
        context.LogInfo("Asset Browser loading...");
        assets = new Dictionary<string, AssetInfo>();
        context.RegisterService("AssetBrowser", this);
    }

    public override void OnInitialize(PluginContext context)
    {
        // Check for hot reload support
        hotReload = context.GetService<HotReloadPlugin>("HotReload");
        if (hotReload != null)
        {
            context.LogInfo("Hot reload integration enabled");
            context.Subscribe(OnAssetReloaded);
        }

        // Scan for assets
        ScanAssets(context);
    }

    private void ScanAssets(PluginContext context)
    {
        // Scan asset directory
        context.LogInfo("Scanning assets...");
        // Implementation here
    }

    private void OnAssetReloaded(PluginEvent evt)
    {
        if (evt.EventType == "AssetReload")
        {
            var filePath = evt.GetData<string>("FilePath");
            RefreshAsset(filePath);
        }
    }

    private void RefreshAsset(string filePath)
    {
        // Refresh asset in browser
    }

    public IEnumerable<AssetInfo> GetAssets() => assets.Values;

    public override void OnUnload(PluginContext context)
    {
        context.UnregisterService("AssetBrowser");
        assets.Clear();
        context.LogInfo("Asset Browser unloaded");
    }
}

public class AssetInfo
{
    public string Name { get; set; }
    public string Path { get; set; }
    public string Type { get; set; }
    public long Size { get; set; }
}
```

## Summary

The plugin system provides a robust foundation for extending the Mono3D Game Engine. Key takeaways:

1. **Use the Plugin base class** for convenience
2. **Declare dependencies** properly in metadata
3. **Clean up resources** in OnUnload
4. **Use services** for inter-plugin communication
5. **Use events** for loose coupling
6. **Handle errors** gracefully
7. **Follow semantic versioning**
8. **Keep updates lightweight**

For more examples, see the `ExamplePlugins.cs` file in the Plugins directory.
