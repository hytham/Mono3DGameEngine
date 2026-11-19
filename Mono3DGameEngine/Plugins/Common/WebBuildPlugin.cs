using Mono3DGameEngine.Plugins;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Linq;

namespace Mono3DGameEngine.Plugins.Common
{
    /// <summary>
    /// Plugin for building games to target the web using Three.js and WebAssembly.
    /// </summary>
    [Plugin("web-build", "Web Build System")]
    public class WebBuildPlugin : Plugin
    {
        private string outputDirectory = "build/web";
        private string projectPath;
        private WebBuildConfiguration config;
        private List<string> buildLog;
        private PluginContext pluginContext;

        protected override PluginMetadata CreateMetadata()
        {
            return new PluginMetadata
            {
                Id = "web-build",
                Name = "Web Build System",
                Version = new Version(1, 0, 0),
                Author = "Engine Developer",
                Description = "Build games for web using Three.js and WebAssembly (Blazor)",
                MinEngineVersion = new Version(1, 0, 0),
                Tags = { "Build", "Web", "WebAssembly", "Three.js", "Blazor" }
            };
        }

        public override void OnLoad(PluginContext context)
        {
            context.LogInfo("Web Build plugin loading...");
            
            pluginContext = context;
            buildLog = new List<string>();
            config = new WebBuildConfiguration();
            
            context.RegisterService("WebBuild", this);
        }

        public override void OnInitialize(PluginContext context)
        {
            context.LogInfo("Web Build initialized");
            
            // Subscribe to build events
            context.Subscribe(OnBuildEvent);
            
            // Load configuration
            LoadConfiguration(context);
        }

        private void LoadConfiguration(PluginContext context)
        {
            projectPath = Directory.GetCurrentDirectory();
            config.ProjectName = Path.GetFileName(projectPath);
            config.OutputPath = Path.Combine(projectPath, outputDirectory);
        }

        private void OnBuildEvent(PluginEvent evt)
        {
            switch (evt.EventType)
            {
                case "BuildWeb":
                    var configuration = evt.GetData<string>("Configuration") ?? "Release";
                    BuildForWeb(configuration);
                    break;
                    
                case "ServeWeb":
                    var port = evt.GetData<int?>("Port") ?? 8080;
                    ServeWebBuild(port);
                    break;
                    
                case "CleanWebBuild":
                    CleanBuild();
                    break;
            }
        }

        // Main build method
        public bool BuildForWeb(string configuration = "Release")
        {
            buildLog.Clear();
            Log("Starting web build...");
            
            try
            {
                // Step 1: Create Blazor WebAssembly project structure
                if (!CreateBlazorProject())
                    return false;
                
                // Step 2: Generate Three.js bridge code
                if (!GenerateThreeJSBridge())
                    return false;
                
                // Step 3: Copy game code and adapt for web
                if (!PrepareGameCode())
                    return false;
                
                // Step 4: Generate HTML/JS entry point
                if (!GenerateWebEntryPoint())
                    return false;
                
                // Step 5: Build Blazor project
                if (!BuildBlazorProject(configuration))
                    return false;
                
                // Step 6: Copy assets
                if (!CopyAssets())
                    return false;
                
                // Step 7: Generate final HTML and setup
                if (!GenerateFinalOutput())
                    return false;
                
                Log($"Web build completed successfully!");
                Log($"Output: {config.OutputPath}");
                
                BroadcastBuildComplete(true);
                return true;
            }
            catch (Exception ex)
            {
                Log($"Build failed: {ex.Message}");
                BroadcastBuildComplete(false, ex.Message);
                return false;
            }
        }

        private bool CreateBlazorProject()
        {
            Log("Creating Blazor WebAssembly project structure...");
            
            var blazorPath = Path.Combine(config.OutputPath, "BlazorApp");
            
            if (!Directory.Exists(blazorPath))
            {
                Directory.CreateDirectory(blazorPath);
                
                // Create basic Blazor project structure
                Directory.CreateDirectory(Path.Combine(blazorPath, "wwwroot"));
                Directory.CreateDirectory(Path.Combine(blazorPath, "Pages"));
                Directory.CreateDirectory(Path.Combine(blazorPath, "Shared"));
            }
            
            // Generate .csproj file
            GenerateBlazorProjectFile(blazorPath);
            
            return true;
        }

        private void GenerateBlazorProjectFile(string blazorPath)
        {
            var csprojContent = $@"<Project Sdk=""Microsoft.NET.Sdk.BlazorWebAssembly"">
  <PropertyGroup>
    <TargetFramework>net6.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <AssemblyName>{config.ProjectName}.Web</AssemblyName>
    <RootNamespace>{config.ProjectName}.Web</RootNamespace>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include=""Microsoft.AspNetCore.Components.WebAssembly"" Version=""6.0.*"" />
    <PackageReference Include=""Microsoft.AspNetCore.Components.WebAssembly.DevServer"" Version=""6.0.*"" PrivateAssets=""all"" />
  </ItemGroup>

  <ItemGroup>
    <Reference Include=""MonoGame.Framework"">
      <HintPath>../../bin/Debug/net6.0/MonoGame.Framework.dll</HintPath>
    </Reference>
  </ItemGroup>
</Project>";

            File.WriteAllText(Path.Combine(blazorPath, $"{config.ProjectName}.Web.csproj"), csprojContent);
        }

        private bool GenerateThreeJSBridge()
        {
            Log("Generating Three.js bridge...");
            
            var wwwrootPath = Path.Combine(config.OutputPath, "BlazorApp", "wwwroot");
            Directory.CreateDirectory(wwwrootPath);
            
            // Generate Three.js integration JavaScript
            var threeJSBridge = GenerateThreeJSBridgeCode();
            File.WriteAllText(Path.Combine(wwwrootPath, "threejs-bridge.js"), threeJSBridge);
            
            // Generate C# interop
            var csharpInterop = GenerateCSharpInterop();
            File.WriteAllText(Path.Combine(config.OutputPath, "BlazorApp", "ThreeJSInterop.cs"), csharpInterop);
            
            return true;
        }

        private string GenerateThreeJSBridgeCode()
        {
            return @"// Three.js Bridge for Mono3DGameEngine
import * as THREE from 'https://cdn.jsdelivr.net/npm/three@0.160.0/build/three.module.js';

class GameRenderer {
    constructor(canvasId) {
        this.canvas = document.getElementById(canvasId);
        this.scene = new THREE.Scene();
        this.camera = new THREE.PerspectiveCamera(75, window.innerWidth / window.innerHeight, 0.1, 1000);
        this.renderer = new THREE.WebGLRenderer({ canvas: this.canvas, antialias: true });
        this.renderer.setSize(window.innerWidth, window.innerHeight);
        this.meshes = new Map();
        this.materials = new Map();
        this.textures = new Map();
        this.lights = new Map();
        
        // Default setup
        this.camera.position.z = 5;
        this.renderer.setClearColor(0x000000, 1);
        
        // Handle window resize
        window.addEventListener('resize', () => this.onResize());
    }
    
    onResize() {
        this.camera.aspect = window.innerWidth / window.innerHeight;
        this.camera.updateProjectionMatrix();
        this.renderer.setSize(window.innerWidth, window.innerHeight);
    }
    
    // Camera methods
    setCameraPosition(x, y, z) {
        this.camera.position.set(x, y, z);
    }
    
    setCameraRotation(x, y, z) {
        this.camera.rotation.set(x, y, z);
    }
    
    setCameraFOV(fov) {
        this.camera.fov = fov;
        this.camera.updateProjectionMatrix();
    }
    
    // Mesh methods
    createMesh(id, geometryType, materialData) {
        let geometry;
        
        switch(geometryType) {
            case 'box':
                geometry = new THREE.BoxGeometry(1, 1, 1);
                break;
            case 'sphere':
                geometry = new THREE.SphereGeometry(1, 32, 32);
                break;
            case 'plane':
                geometry = new THREE.PlaneGeometry(1, 1);
                break;
            case 'cylinder':
                geometry = new THREE.CylinderGeometry(1, 1, 1, 32);
                break;
            default:
                geometry = new THREE.BoxGeometry(1, 1, 1);
        }
        
        const material = new THREE.MeshPhongMaterial({
            color: materialData.color || 0xffffff,
            wireframe: materialData.wireframe || false
        });
        
        const mesh = new THREE.Mesh(geometry, material);
        this.meshes.set(id, mesh);
        this.scene.add(mesh);
        
        return id;
    }
    
    createCustomMesh(id, vertices, indices, normals, uvs, materialData) {
        const geometry = new THREE.BufferGeometry();
        
        geometry.setAttribute('position', new THREE.Float32BufferAttribute(vertices, 3));
        if (indices) geometry.setIndex(indices);
        if (normals) geometry.setAttribute('normal', new THREE.Float32BufferAttribute(normals, 3));
        if (uvs) geometry.setAttribute('uv', new THREE.Float32BufferAttribute(uvs, 2));
        
        if (!normals) geometry.computeVertexNormals();
        
        const material = new THREE.MeshPhongMaterial({
            color: materialData.color || 0xffffff,
            wireframe: materialData.wireframe || false
        });
        
        const mesh = new THREE.Mesh(geometry, material);
        this.meshes.set(id, mesh);
        this.scene.add(mesh);
        
        return id;
    }
    
    updateMeshVertices(id, vertices) {
        const mesh = this.meshes.get(id);
        if (!mesh) return;
        
        mesh.geometry.setAttribute('position', new THREE.Float32BufferAttribute(vertices, 3));
        mesh.geometry.computeVertexNormals();
        mesh.geometry.attributes.position.needsUpdate = true;
    }
    
    setMeshPosition(id, x, y, z) {
        const mesh = this.meshes.get(id);
        if (mesh) mesh.position.set(x, y, z);
    }
    
    setMeshRotation(id, x, y, z) {
        const mesh = this.meshes.get(id);
        if (mesh) mesh.rotation.set(x, y, z);
    }
    
    setMeshScale(id, x, y, z) {
        const mesh = this.meshes.get(id);
        if (mesh) mesh.scale.set(x, y, z);
    }
    
    removeMesh(id) {
        const mesh = this.meshes.get(id);
        if (mesh) {
            this.scene.remove(mesh);
            mesh.geometry.dispose();
            mesh.material.dispose();
            this.meshes.delete(id);
        }
    }
    
    // Lighting
    addDirectionalLight(id, color, intensity, x, y, z) {
        const light = new THREE.DirectionalLight(color, intensity);
        light.position.set(x, y, z);
        this.lights.set(id, light);
        this.scene.add(light);
    }
    
    addPointLight(id, color, intensity, x, y, z, distance) {
        const light = new THREE.PointLight(color, intensity, distance);
        light.position.set(x, y, z);
        this.lights.set(id, light);
        this.scene.add(light);
    }
    
    addAmbientLight(id, color, intensity) {
        const light = new THREE.AmbientLight(color, intensity);
        this.lights.set(id, light);
        this.scene.add(light);
    }
    
    // Textures
    loadTexture(id, url) {
        const loader = new THREE.TextureLoader();
        const texture = loader.load(url);
        this.textures.set(id, texture);
        return id;
    }
    
    applyTexture(meshId, textureId) {
        const mesh = this.meshes.get(meshId);
        const texture = this.textures.get(textureId);
        if (mesh && texture) {
            mesh.material.map = texture;
            mesh.material.needsUpdate = true;
        }
    }
    
    // Rendering
    render() {
        this.renderer.render(this.scene, this.camera);
    }
    
    setClearColor(color, alpha) {
        this.renderer.setClearColor(color, alpha);
    }
}

// Global instance
window.gameRenderer = null;

window.initGameRenderer = function(canvasId) {
    window.gameRenderer = new GameRenderer(canvasId);
    return true;
};

window.renderFrame = function() {
    if (window.gameRenderer) {
        window.gameRenderer.render();
    }
};

export { GameRenderer };";
        }

        private string GenerateCSharpInterop()
        {
            return $@"using Microsoft.JSInterop;
using System;
using System.Threading.Tasks;

namespace {config.ProjectName}.Web
{{
    public class ThreeJSInterop
    {{
        private readonly IJSRuntime jsRuntime;
        
        public ThreeJSInterop(IJSRuntime jsRuntime)
        {{
            this.jsRuntime = jsRuntime;
        }}
        
        public async Task<bool> InitializeRenderer(string canvasId)
        {{
            return await jsRuntime.InvokeAsync<bool>(""initGameRenderer"", canvasId);
        }}
        
        public async Task RenderFrame()
        {{
            await jsRuntime.InvokeVoidAsync(""renderFrame"");
        }}
        
        // Camera
        public async Task SetCameraPosition(float x, float y, float z)
        {{
            await jsRuntime.InvokeVoidAsync(""gameRenderer.setCameraPosition"", x, y, z);
        }}
        
        public async Task SetCameraRotation(float x, float y, float z)
        {{
            await jsRuntime.InvokeVoidAsync(""gameRenderer.setCameraRotation"", x, y, z);
        }}
        
        // Mesh creation
        public async Task<string> CreateMesh(string id, string geometryType, object materialData)
        {{
            return await jsRuntime.InvokeAsync<string>(""gameRenderer.createMesh"", id, geometryType, materialData);
        }}
        
        public async Task<string> CreateCustomMesh(string id, float[] vertices, int[] indices, float[] normals, float[] uvs, object materialData)
        {{
            return await jsRuntime.InvokeAsync<string>(""gameRenderer.createCustomMesh"", id, vertices, indices, normals, uvs, materialData);
        }}
        
        public async Task UpdateMeshVertices(string id, float[] vertices)
        {{
            await jsRuntime.InvokeVoidAsync(""gameRenderer.updateMeshVertices"", id, vertices);
        }}
        
        public async Task SetMeshPosition(string id, float x, float y, float z)
        {{
            await jsRuntime.InvokeVoidAsync(""gameRenderer.setMeshPosition"", id, x, y, z);
        }}
        
        public async Task SetMeshRotation(string id, float x, float y, float z)
        {{
            await jsRuntime.InvokeVoidAsync(""gameRenderer.setMeshRotation"", id, x, y, z);
        }}
        
        public async Task SetMeshScale(string id, float x, float y, float z)
        {{
            await jsRuntime.InvokeVoidAsync(""gameRenderer.setMeshScale"", id, x, y, z);
        }}
        
        // Lighting
        public async Task AddDirectionalLight(string id, int color, float intensity, float x, float y, float z)
        {{
            await jsRuntime.InvokeVoidAsync(""gameRenderer.addDirectionalLight"", id, color, intensity, x, y, z);
        }}
        
        public async Task AddPointLight(string id, int color, float intensity, float x, float y, float z, float distance)
        {{
            await jsRuntime.InvokeVoidAsync(""gameRenderer.addPointLight"", id, color, intensity, x, y, z, distance);
        }}
        
        public async Task AddAmbientLight(string id, int color, float intensity)
        {{
            await jsRuntime.InvokeVoidAsync(""gameRenderer.addAmbientLight"", id, color, intensity);
        }}
        
        // Textures
        public async Task<string> LoadTexture(string id, string url)
        {{
            return await jsRuntime.InvokeAsync<string>(""gameRenderer.loadTexture"", id, url);
        }}
        
        public async Task ApplyTexture(string meshId, string textureId)
        {{
            await jsRuntime.InvokeVoidAsync(""gameRenderer.applyTexture"", meshId, textureId);
        }}
    }}
}}";
        }

        private bool PrepareGameCode()
        {
            Log("Preparing game code for web...");
            
            // Create adapter that bridges MonoGame API to Three.js
            var adapterCode = GenerateWebAdapter();
            var blazorPath = Path.Combine(config.OutputPath, "BlazorApp");
            File.WriteAllText(Path.Combine(blazorPath, "WebGraphicsAdapter.cs"), adapterCode);
            
            return true;
        }

        private string GenerateWebAdapter()
        {
            return $@"using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace {config.ProjectName}.Web
{{
    /// <summary>
    /// Adapts MonoGame GraphicsDevice calls to Three.js via interop
    /// </summary>
    public class WebGraphicsAdapter
    {{
        private readonly ThreeJSInterop interop;
        private Dictionary<string, string> meshIds;
        private int meshCounter = 0;
        
        public WebGraphicsAdapter(ThreeJSInterop interop)
        {{
            this.interop = interop;
            meshIds = new Dictionary<string, string>();
        }}
        
        public async Task Initialize(string canvasId)
        {{
            await interop.InitializeRenderer(canvasId);
        }}
        
        public async Task RenderFrame()
        {{
            await interop.RenderFrame();
        }}
        
        public async Task<string> DrawMesh(VertexPositionNormalTexture[] vertices, int[] indices, Matrix world, Material material)
        {{
            var id = $""mesh_{{meshCounter++}}"";
            
            // Convert vertices to float arrays
            var positions = new float[vertices.Length * 3];
            var normals = new float[vertices.Length * 3];
            var uvs = new float[vertices.Length * 2];
            
            for (int i = 0; i < vertices.Length; i++)
            {{
                positions[i * 3] = vertices[i].Position.X;
                positions[i * 3 + 1] = vertices[i].Position.Y;
                positions[i * 3 + 2] = vertices[i].Position.Z;
                
                normals[i * 3] = vertices[i].Normal.X;
                normals[i * 3 + 1] = vertices[i].Normal.Y;
                normals[i * 3 + 2] = vertices[i].Normal.Z;
                
                uvs[i * 2] = vertices[i].TextureCoordinate.X;
                uvs[i * 2 + 1] = vertices[i].TextureCoordinate.Y;
            }}
            
            var materialData = new {{
                color = ColorToHex(material.DiffuseColor),
                wireframe = false
            }};
            
            await interop.CreateCustomMesh(id, positions, indices, normals, uvs, materialData);
            
            // Apply world transform
            Vector3 position, scale;
            Quaternion rotation;
            world.Decompose(out scale, out rotation, out position);
            
            await interop.SetMeshPosition(id, position.X, position.Y, position.Z);
            await interop.SetMeshScale(id, scale.X, scale.Y, scale.Z);
            
            var euler = QuaternionToEuler(rotation);
            await interop.SetMeshRotation(id, euler.X, euler.Y, euler.Z);
            
            return id;
        }}
        
        private int ColorToHex(Vector3 color)
        {{
            int r = (int)(color.X * 255);
            int g = (int)(color.Y * 255);
            int b = (int)(color.Z * 255);
            return (r << 16) | (g << 8) | b;
        }}
        
        private Vector3 QuaternionToEuler(Quaternion q)
        {{
            // Convert quaternion to Euler angles
            float x = (float)Math.Atan2(2 * (q.W * q.X + q.Y * q.Z), 1 - 2 * (q.X * q.X + q.Y * q.Y));
            float y = (float)Math.Asin(2 * (q.W * q.Y - q.Z * q.X));
            float z = (float)Math.Atan2(2 * (q.W * q.Z + q.X * q.Y), 1 - 2 * (q.Y * q.Y + q.Z * q.Z));
            return new Vector3(x, y, z);
        }}
    }}
    
    // Simplified Material class for web
    public class Material
    {{
        public Vector3 DiffuseColor {{ get; set; }} = Vector3.One;
        public string TexturePath {{ get; set; }}
    }}
}}";
        }

        private bool GenerateWebEntryPoint()
        {
            Log("Generating web entry point...");
            
            var blazorPath = Path.Combine(config.OutputPath, "BlazorApp");
            
            // Generate Program.cs
            var programCode = $@"using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using {config.ProjectName}.Web;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>(""#app"");
builder.RootComponents.Add<HeadOutlet>(""head::after"");

builder.Services.AddScoped<ThreeJSInterop>();

await builder.Build().RunAsync();";
            
            File.WriteAllText(Path.Combine(blazorPath, "Program.cs"), programCode);
            
            // Generate App.razor
            var appCode = @"<Router AppAssembly=""@typeof(App).Assembly"">
    <Found Context=""routeData"">
        <RouteView RouteData=""@routeData"" DefaultLayout=""@typeof(MainLayout)"" />
    </Found>
    <NotFound>
        <PageTitle>Not found</PageTitle>
        <LayoutView Layout=""@typeof(MainLayout)"">
            <p role=""alert"">Sorry, there's nothing at this address.</p>
        </LayoutView>
    </NotFound>
</Router>";
            
            File.WriteAllText(Path.Combine(blazorPath, "App.razor"), appCode);
            
            // Generate MainLayout.razor
            Directory.CreateDirectory(Path.Combine(blazorPath, "Shared"));
            var layoutCode = @"@inherits LayoutComponentBase

<div class=""page"">
    <main>
        @Body
    </main>
</div>";
            
            File.WriteAllText(Path.Combine(blazorPath, "Shared", "MainLayout.razor"), layoutCode);
            
            // Generate Index.razor (game page)
            Directory.CreateDirectory(Path.Combine(blazorPath, "Pages"));
            var indexCode = $@"@page ""/""
@inject ThreeJSInterop ThreeJS
@inject IJSRuntime JS

<PageTitle>{config.ProjectName}</PageTitle>

<canvas id=""gameCanvas"" style=""width: 100vw; height: 100vh; display: block;""></canvas>

@code {{
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {{
        if (firstRender)
        {{
            await ThreeJS.InitializeRenderer(""gameCanvas"");
            await StartGameLoop();
        }}
    }}
    
    private async Task StartGameLoop()
    {{
        while (true)
        {{
            await ThreeJS.RenderFrame();
            await Task.Delay(16); // ~60 FPS
        }}
    }}
}}";
            
            File.WriteAllText(Path.Combine(blazorPath, "Pages", "Index.razor"), indexCode);
            
            // Generate index.html
            var wwwrootPath = Path.Combine(blazorPath, "wwwroot");
            var htmlCode = $@"<!DOCTYPE html>
<html lang=""en"">
<head>
    <meta charset=""utf-8"" />
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"" />
    <title>{config.ProjectName}</title>
    <base href=""/"" />
    <style>
        body {{
            margin: 0;
            padding: 0;
            overflow: hidden;
            background: #000;
        }}
        #app {{
            width: 100vw;
            height: 100vh;
        }}
    </style>
</head>
<body>
    <div id=""app"">Loading...</div>
    
    <script src=""_framework/blazor.webassembly.js""></script>
    <script type=""module"" src=""threejs-bridge.js""></script>
</body>
</html>";
            
            File.WriteAllText(Path.Combine(wwwrootPath, "index.html"), htmlCode);
            
            return true;
        }

        private bool BuildBlazorProject(string configuration)
        {
            Log($"Building Blazor project ({configuration})...");
            
            var blazorPath = Path.Combine(config.OutputPath, "BlazorApp");
            
            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = "dotnet",
                    Arguments = $"build -c {configuration}",
                    WorkingDirectory = blazorPath,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                
                var process = Process.Start(startInfo);
                var output = process.StandardOutput.ReadToEnd();
                var error = process.StandardError.ReadToEnd();
                process.WaitForExit();
                
                if (!string.IsNullOrEmpty(output))
                    Log(output);
                if (!string.IsNullOrEmpty(error))
                    Log($"Build warnings/errors: {error}");
                
                if (process.ExitCode != 0)
                {
                    Log($"Build failed with exit code {process.ExitCode}");
                    return false;
                }
                
                // Publish for deployment
                startInfo.Arguments = $"publish -c {configuration} -o {Path.Combine(config.OutputPath, "publish")}";
                process = Process.Start(startInfo);
                process.WaitForExit();
                
                return process.ExitCode == 0;
            }
            catch (Exception ex)
            {
                Log($"Build error: {ex.Message}");
                return false;
            }
        }

        private bool CopyAssets()
        {
            Log("Copying game assets...");
            
            var contentPath = Path.Combine(projectPath, "Content");
            var assetsPath = Path.Combine(config.OutputPath, "publish", "wwwroot", "assets");
            
            if (Directory.Exists(contentPath))
            {
                Directory.CreateDirectory(assetsPath);
                CopyDirectory(contentPath, assetsPath);
            }
            
            return true;
        }

        private void CopyDirectory(string source, string destination)
        {
            foreach (var dir in Directory.GetDirectories(source, "*", SearchOption.AllDirectories))
            {
                Directory.CreateDirectory(dir.Replace(source, destination));
            }
            
            foreach (var file in Directory.GetFiles(source, "*.*", SearchOption.AllDirectories))
            {
                File.Copy(file, file.Replace(source, destination), true);
            }
        }

        private bool GenerateFinalOutput()
        {
            Log("Generating final output...");
            
            // Create deployment package
            var publishPath = Path.Combine(config.OutputPath, "publish", "wwwroot");
            
            // Generate README for deployment
            var readmeContent = $@"# {config.ProjectName} - Web Build

This is a WebAssembly build of your game using Blazor and Three.js.

## Running Locally

You can serve this directory with any static file server:

```bash
# Using Python
python -m http.server 8080

# Using Node.js http-server
npx http-server -p 8080

# Using .NET
dotnet tool install -g dotnet-serve
dotnet serve -p 8080
```

Then open http://localhost:8080 in your browser.

## Deployment

Upload the contents of this directory to any static hosting service:
- GitHub Pages
- Netlify
- Vercel
- Azure Static Web Apps
- AWS S3 + CloudFront

## Requirements

Modern browser with WebAssembly support:
- Chrome 57+
- Firefox 52+
- Safari 11+
- Edge 16+

## Assets

Game assets are located in the `/assets` directory.

## Performance

For best performance:
- Use Release configuration builds
- Enable gzip/brotli compression on your web server
- Use a CDN for static assets
- Consider WebGL 2.0 features for advanced graphics

Built with Mono3DGameEngine Web Build Plugin
";
            
            File.WriteAllText(Path.Combine(publishPath, "README.md"), readmeContent);
            
            return true;
        }

        public void ServeWebBuild(int port = 8080)
        {
            Log($"Starting local web server on port {port}...");
            
            var publishPath = Path.Combine(config.OutputPath, "publish", "wwwroot");
            
            if (!Directory.Exists(publishPath))
            {
                Log("No build found. Run BuildForWeb first.");
                return;
            }
            
            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = "dotnet",
                    Arguments = $"serve -p {port} -d \"{publishPath}\"",
                    UseShellExecute = false
                };
                
                Process.Start(startInfo);
                Log($"Server started at http://localhost:{port}");
                Log("Press Ctrl+C to stop the server");
            }
            catch (Exception ex)
            {
                Log($"Failed to start server: {ex.Message}");
                Log("Make sure 'dotnet serve' tool is installed:");
                Log("  dotnet tool install -g dotnet-serve");
            }
        }

        public void CleanBuild()
        {
            Log("Cleaning build directory...");
            
            if (Directory.Exists(config.OutputPath))
            {
                Directory.Delete(config.OutputPath, true);
                Log("Build directory cleaned");
            }
        }

        private void Log(string message)
        {
            buildLog.Add($"[WebBuild] {message}");
            Console.WriteLine(message);
        }

        private void BroadcastBuildComplete(bool success, string error = null)
        {
            var evt = new PluginEvent(success ? "WebBuildComplete" : "WebBuildFailed", Metadata.Id);
            evt.SetData("Success", success);
            evt.SetData("OutputPath", config.OutputPath);
            if (error != null)
                evt.SetData("Error", error);
            
            pluginContext.BroadcastEvent(evt);
        }

        public List<string> GetBuildLog() => new List<string>(buildLog);
        public WebBuildConfiguration GetConfiguration() => config;

        public override void OnUnload(PluginContext context)
        {
            context.UnregisterService("WebBuild");
            context.LogInfo("Web Build plugin unloaded");
        }
    }

    public class WebBuildConfiguration
    {
        public string ProjectName { get; set; }
        public string OutputPath { get; set; }
        public bool OptimizeForSize { get; set; } = true;
        public bool EnableAOT { get; set; } = false; // Ahead-of-time compilation
        public string ThreeJSVersion { get; set; } = "0.160.0";
    }
}
