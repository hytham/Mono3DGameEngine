# Web Build Guide - Three.js & WebAssembly

Build your Mono3D game engine projects for the web using Three.js for rendering and WebAssembly (via Blazor) for game logic.

## Overview

The Web Build Plugin transpiles your C# game code to WebAssembly and creates a Three.js-based renderer that runs in the browser. This allows you to deploy your games to the web without rewriting code.

## Quick Start

### 1. Prerequisites

Install required tools:

```bash
# .NET 6.0 SDK or later
dotnet --version

# dotnet-serve for local testing (optional)
dotnet tool install -g dotnet-serve
```

### 2. Load the Plugin

```csharp
using Mono3DGameEngine.Plugins.Common;

var pluginManager = new PluginManager();
pluginManager.LoadPlugin(new WebBuildPlugin());
pluginManager.Initialize(pluginContext);
```

### 3. Build for Web

```csharp
// Get the web build service
var webBuild = pluginManager.GetService<WebBuildPlugin>("WebBuild");

// Build for web (Release configuration)
bool success = webBuild.BuildForWeb("Release");

if (success)
{
    Console.WriteLine("Build completed! Check build/web/publish/wwwroot");
}
```

### 4. Test Locally

```csharp
// Start local web server
webBuild.ServeWebBuild(8080);

// Open browser to http://localhost:8080
```

## Architecture

### Components

1. **Blazor WebAssembly**
   - Compiles C# code to WebAssembly
   - Runs game logic in the browser
   - Provides .NET runtime in the browser

2. **Three.js Bridge**
   - JavaScript layer that interfaces with Three.js
   - Handles 3D rendering, meshes, materials, lighting
   - Communicates with C# via JS Interop

3. **WebGraphicsAdapter**
   - C# adapter that translates MonoGame API calls to Three.js
   - Converts vertices, transforms, materials
   - Bridges the gap between MonoGame and Three.js

### Data Flow

```
C# Game Code → WebGraphicsAdapter → ThreeJSInterop → JavaScript Bridge → Three.js → WebGL
```

## Build Process

The plugin performs these steps:

1. **Create Blazor Project** - Generates Blazor WebAssembly project structure
2. **Generate Three.js Bridge** - Creates JavaScript glue code
3. **Prepare Game Code** - Adapts MonoGame API for web
4. **Generate Entry Point** - Creates HTML/Razor pages
5. **Build & Publish** - Compiles to WebAssembly
6. **Copy Assets** - Bundles game assets
7. **Package Output** - Creates deployable web app

## Usage Examples

### Basic Build

```csharp
var webBuild = pluginManager.GetService<WebBuildPlugin>("WebBuild");

// Build for web
webBuild.BuildForWeb("Release");
```

### Via Events

```csharp
// Trigger build via event system
pluginContext.BroadcastEvent(new PluginEvent("BuildWeb", "game")
{
    ["Configuration"] = "Release"
});

// Subscribe to completion event
pluginContext.Subscribe((PluginEvent evt) =>
{
    if (evt.EventType == "WebBuildComplete")
    {
        var outputPath = evt.GetData<string>("OutputPath");
        Console.WriteLine($"Build output: {outputPath}");
    }
});
```

### Local Testing

```csharp
// Build and serve
webBuild.BuildForWeb("Release");
webBuild.ServeWebBuild(8080);

// Or via event
pluginContext.BroadcastEvent(new PluginEvent("ServeWeb", "game")
{
    ["Port"] = 8080
});
```

### Clean Build

```csharp
// Clean build directory
webBuild.CleanBuild();

// Or via event
pluginContext.BroadcastEvent(new PluginEvent("CleanWebBuild", "game"));
```

## Configuration

```csharp
var config = webBuild.GetConfiguration();

// Project name (auto-detected)
config.ProjectName = "MyGame";

// Output path
config.OutputPath = "build/web";

// Optimize for size (slower startup, smaller download)
config.OptimizeForSize = true;

// Enable AOT compilation (requires .NET 7+)
config.EnableAOT = false;

// Three.js version to use
config.ThreeJSVersion = "0.160.0";
```

## Supported Features

### ✅ Fully Supported

- **3D Meshes** - Boxes, spheres, planes, cylinders, custom geometry
- **Materials** - Diffuse color, wireframe
- **Lighting** - Directional, point, ambient lights
- **Transforms** - Position, rotation, scale
- **Camera** - Position, rotation, field of view
- **Textures** - Image textures (PNG, JPG)
- **Dynamic Geometry** - Vertex updates (procedural effects)

### ⚠️ Partial Support

- **Audio** - HTML5 Web Audio API (different from MonoGame)
- **Input** - Keyboard/mouse via JavaScript events
- **Shaders** - Limited to Three.js materials
- **Post-Processing** - Via Three.js post-processing

### ❌ Not Supported

- **Video Playback** - Use HTML5 `<video>` element instead
- **File I/O** - Use browser storage APIs
- **Threading** - Limited by browser WebAssembly support
- **Networking** - Use WebSockets instead of TCP

## Game Adaptation

### Converting MonoGame Code

Most MonoGame code works as-is, but some adaptations may be needed:

#### Graphics

```csharp
// MonoGame style (works)
var vertices = new VertexPositionNormalTexture[...];
var indices = new int[...];

// Web adapter handles conversion
webAdapter.DrawMesh(vertices, indices, world, material);
```

#### Input

```csharp
// Use Blazor's input handling
@inject IJSRuntime JS

@code {
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await JS.InvokeVoidAsync("setupInputHandlers");
        }
    }
}
```

#### Audio

```csharp
// Use HTML5 Audio or Web Audio API
await JS.InvokeVoidAsync("playSound", "assets/sounds/explosion.wav");
```

## Deployment

### Build Output Structure

```
build/web/publish/wwwroot/
├── index.html              # Entry point
├── _framework/             # Blazor/WASM files
│   ├── blazor.webassembly.js
│   ├── dotnet.wasm
│   └── [your-game].dll
├── threejs-bridge.js       # Three.js integration
├── assets/                 # Game assets
│   ├── textures/
│   ├── models/
│   └── sounds/
└── README.md              # Deployment guide
```

### Hosting Options

#### GitHub Pages

```bash
cd build/web/publish/wwwroot
git init
git add .
git commit -m "Deploy web build"
git branch -M gh-pages
git remote add origin https://github.com/username/repo.git
git push -f origin gh-pages
```

#### Netlify

```bash
# Install Netlify CLI
npm install -g netlify-cli

# Deploy
cd build/web/publish/wwwroot
netlify deploy --prod
```

#### Static File Server

```bash
# Python
python -m http.server 8080

# Node.js
npx http-server -p 8080

# .NET
dotnet serve -p 8080
```

## Performance Optimization

### Build Optimizations

```bash
# Use Release configuration
dotnet publish -c Release

# Enable trimming (reduces size)
dotnet publish -c Release /p:PublishTrimmed=true

# Enable AOT compilation (.NET 7+)
dotnet publish -c Release /p:RunAOTCompilation=true
```

### Runtime Optimizations

```javascript
// In threejs-bridge.js

// Enable hardware acceleration
this.renderer = new THREE.WebGLRenderer({
    canvas: this.canvas,
    antialias: true,
    powerPreference: "high-performance"
});

// Optimize for mobile
if (isMobile()) {
    this.renderer.setPixelRatio(1);
} else {
    this.renderer.setPixelRatio(window.devicePixelRatio);
}
```

### Asset Optimization

```bash
# Compress textures
# Use tools like ImageOptim, TinyPNG

# Convert to WebP format
ffmpeg -i texture.png -quality 80 texture.webp

# Compress models
# Use glTF with Draco compression
```

## Debugging

### Browser Console

```javascript
// Access game renderer
window.gameRenderer.scene
window.gameRenderer.camera
window.gameRenderer.meshes

// Debug mesh positions
for (let [id, mesh] of window.gameRenderer.meshes) {
    console.log(id, mesh.position);
}
```

### Blazor DevTools

```bash
# Enable detailed errors
export ASPNETCORE_ENVIRONMENT=Development

# View WebAssembly debugging in Chrome
chrome://inspect
```

### Build Logs

```csharp
var buildLog = webBuild.GetBuildLog();
foreach (var entry in buildLog)
{
    Console.WriteLine(entry);
}
```

## Troubleshooting

### Build Fails

**Problem:** "dotnet command not found"
```bash
# Install .NET SDK
https://dotnet.microsoft.com/download
```

**Problem:** Blazor templates missing
```bash
dotnet new --install Microsoft.AspNetCore.Components.WebAssembly.Templates
```

### Runtime Errors

**Problem:** Black screen in browser
- Check browser console for errors
- Verify Three.js loaded correctly
- Check WebGL support: https://get.webgl.org/

**Problem:** Assets not loading
- Check browser network tab
- Verify asset paths are correct
- Enable CORS if loading from different domain

**Problem:** Low FPS
- Reduce mesh complexity
- Use texture compression
- Enable frustum culling
- Reduce draw calls

## Advanced Features

### Custom Three.js Materials

```javascript
// In threejs-bridge.js
customMaterial(materialData) {
    return new THREE.ShaderMaterial({
        uniforms: materialData.uniforms,
        vertexShader: materialData.vertexShader,
        fragmentShader: materialData.fragmentShader
    });
}
```

### Post-Processing

```javascript
import { EffectComposer } from 'three/examples/jsm/postprocessing/EffectComposer.js';
import { RenderPass } from 'three/examples/jsm/postprocessing/RenderPass.js';
import { BloomPass } from 'three/examples/jsm/postprocessing/BloomPass.js';

// Add to GameRenderer
this.composer = new EffectComposer(this.renderer);
this.composer.addPass(new RenderPass(this.scene, this.camera));
this.composer.addPass(new BloomPass());

// In render()
this.composer.render();
```

### Progressive Web App

```json
// manifest.json
{
    "name": "My Game",
    "short_name": "Game",
    "start_url": "/",
    "display": "fullscreen",
    "orientation": "landscape",
    "icons": [
        {
            "src": "icon-192.png",
            "sizes": "192x192",
            "type": "image/png"
        }
    ]
}
```

## Limitations

1. **Performance** - WebAssembly is slower than native code (~50-80% speed)
2. **File Size** - Initial download includes .NET runtime (~2-5 MB compressed)
3. **Startup Time** - WASM initialization takes 1-3 seconds
4. **Browser Support** - Requires modern browsers with WebAssembly
5. **Memory** - Limited by browser memory constraints
6. **Threading** - Limited multithreading support

## Best Practices

1. **Optimize Assets** - Compress textures, use WebP, reduce mesh complexity
2. **Lazy Loading** - Load assets on demand, not all at startup
3. **Object Pooling** - Reuse objects instead of creating new ones
4. **Level Streaming** - Load/unload levels dynamically
5. **Error Handling** - Graceful degradation for unsupported features
6. **Progressive Enhancement** - Detect capabilities and adjust quality
7. **Testing** - Test on multiple browsers and devices
8. **Analytics** - Track performance metrics and errors

## Examples

See the [WEB_EXAMPLES.md](WEB_EXAMPLES.md) file for complete game examples adapted for web deployment.

## Resources

- [Three.js Documentation](https://threejs.org/docs/)
- [Blazor WebAssembly Docs](https://docs.microsoft.com/aspnet/core/blazor/)
- [WebAssembly Spec](https://webassembly.org/)
- [WebGL Fundamentals](https://webglfundamentals.org/)

## Support

For issues and questions:
- Check the browser console for errors
- Review build logs
- Verify prerequisites are installed
- Test on different browsers
- Check network tab for asset loading issues
