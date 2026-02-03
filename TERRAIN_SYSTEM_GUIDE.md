# Terrain System Guide

## Overview

The Mono3DGameEngine terrain system provides a comprehensive solution for creating, rendering, and interacting with 3D terrains in your games. It supports:

- **Heightmap-based terrain** - Load from images or raw data
- **Procedural generation** - Create terrains using Perlin noise and other algorithms
- **Texture splatting** - Blend multiple textures based on height, slope, or custom maps
- **LOD support** - Terrain chunks with Level of Detail for large worlds
- **Physics integration** - Collision detection and raycasting
- **Easy-to-use API** - Simple integration into your game

## Table of Contents

1. [Quick Start](#quick-start)
2. [Creating Terrains](#creating-terrains)
3. [Procedural Generation](#procedural-generation)
4. [Heightmap Loading](#heightmap-loading)
5. [Terrain Materials](#terrain-materials)
6. [Large Terrain Systems](#large-terrain-systems)
7. [Physics Integration](#physics-integration)
8. [Advanced Features](#advanced-features)

---

## Quick Start

### Basic Terrain Setup

```csharp
using Mono3DGameEngine.Terrain;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

public class MyGame : Game
{
    private Terrain terrain;
    private BasicEffect terrainEffect;
    
    protected override void LoadContent()
    {
        // Create a simple procedurally generated terrain
        float[,] heightMap = TerrainGenerator.GenerateHills(129, 129, scale: 80f);
        
        terrain = new Terrain(GraphicsDevice, heightMap, 
            position: Vector3.Zero, 
            scale: new Vector3(2f, 50f, 2f));
        
        // Set up a basic effect for rendering
        terrainEffect = new BasicEffect(GraphicsDevice);
        terrain.Material = new TerrainMaterial(terrainEffect);
    }
    
    protected override void Update(GameTime gameTime)
    {
        terrain.Update();
        base.Update(gameTime);
    }
    
    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.CornflowerBlue);
        
        // Draw the terrain
        terrain.Draw(Matrix.Identity, camera.View, camera.Projection);
        
        base.Draw(gameTime);
    }
}
```

---

## Creating Terrains

### Method 1: From Dimensions

Create a flat terrain of a specific size:

```csharp
// Create a 128x128 flat terrain
var terrain = new Terrain(GraphicsDevice, width: 128, height: 128,
    position: Vector3.Zero,
    scale: new Vector3(2f, 20f, 2f)); // X/Z spacing, Y height scale
```

### Method 2: From Heightmap Array

Create terrain from a pre-generated heightmap:

```csharp
// Generate or load heightmap
float[,] heightMap = new float[128, 128];
// ... populate heightMap ...

var terrain = new Terrain(GraphicsDevice, heightMap,
    position: new Vector3(-128f, 0f, -128f),
    scale: new Vector3(2f, 50f, 2f));
```

### Modifying Terrain Heights

```csharp
// Set individual heights
terrain.SetHeight(x: 64, z: 64, height: 1.5f);

// Get height at position
float height = terrain.GetHeight(x: 32, z: 32);

// Get interpolated world height
float worldHeight = terrain.GetHeightAtWorldPosition(worldX: 100f, worldZ: 50f);
```

---

## Procedural Generation

### Perlin Noise Terrain

```csharp
// Generate with custom parameters
float[,] heightMap = TerrainGenerator.GeneratePerlinNoise(
    width: 256,
    height: 256,
    scale: 50f,        // Larger = more stretched features
    octaves: 4,         // More octaves = more detail
    persistence: 0.5f,  // How much each octave contributes
    lacunarity: 2f,     // Frequency multiplier
    seed: 12345         // For reproducible results
);

var terrain = new Terrain(GraphicsDevice, heightMap, 
    scale: new Vector3(1f, 30f, 1f));
```

### Pre-configured Terrain Types

```csharp
// Mountains
float[,] mountains = TerrainGenerator.GenerateMountains(256, 256, seed: 42);

// Rolling hills
float[,] hills = TerrainGenerator.GenerateHills(256, 256, seed: 42);

// Plateaus
float[,] plateaus = TerrainGenerator.GeneratePlateaus(256, 256, steps: 5);

// Island
float[,] island = TerrainGenerator.GenerateIsland(256, 256, seed: 42);
```

### Erosion Simulation

```csharp
// Generate base terrain
float[,] heightMap = TerrainGenerator.GenerateMountains(256, 256);

// Apply erosion for more realistic features
TerrainGenerator.ApplyErosion(
    heightMap,
    iterations: 100000,
    erosionStrength: 0.3f,
    seed: 42
);

var terrain = new Terrain(GraphicsDevice, heightMap);
```

---

## Heightmap Loading

### From Image File

```csharp
// Load from PNG, JPG, or other image formats
float[,] heightMap = HeightmapLoader.LoadFromFile(
    GraphicsDevice,
    "Content/Heightmaps/mountain.png",
    heightScale: 50f  // Scale the height values
);

var terrain = new Terrain(GraphicsDevice, heightMap);
```

### From Texture

```csharp
// If you already have a loaded texture
Texture2D heightmapTexture = Content.Load<Texture2D>("Heightmaps/terrain");
float[,] heightMap = HeightmapLoader.LoadFromTexture(heightmapTexture, heightScale: 50f);

var terrain = new Terrain(GraphicsDevice, heightMap);
```

### From Raw 16-bit Data

```csharp
// Load from .raw or .r16 files
float[,] heightMap = HeightmapLoader.LoadFromRaw16(
    "Content/Heightmaps/terrain.raw",
    width: 1024,
    height: 1024,
    heightScale: 100f
);
```

### Heightmap Processing

```csharp
// Normalize heights to 0-1 range
HeightmapLoader.Normalize(heightMap);

// Smooth the terrain
HeightmapLoader.Smooth(heightMap, iterations: 3);

// Create flat terrain
float[,] flatMap = HeightmapLoader.CreateFlat(128, 128, flatHeight: 5f);
```

---

## Terrain Materials

### Basic Material Setup

```csharp
// Create effect
var effect = new BasicEffect(GraphicsDevice)
{
    TextureEnabled = true,
    LightingEnabled = true
};

// Create material
var material = new TerrainMaterial(effect)
{
    DiffuseColor = Color.SaddleBrown,
    AmbientColor = Color.White,
    SpecularColor = Color.White,
    SpecularPower = 16f
};

terrain.Material = material;
```

### Texture Splatting (Multi-texture Blending)

For custom shaders that support splatting:

```csharp
// Load your custom terrain shader
Effect customEffect = Content.Load<Effect>("Shaders/TerrainShader");

var material = new TerrainMaterial(customEffect)
{
    UseTextureSplatting = true
};

// Set textures for each channel (R, G, B, A)
material.SetTexture(0, grassTexture, scale: 10f);   // Red channel
material.SetTexture(1, rockTexture, scale: 8f);     // Green channel
material.SetTexture(2, dirtTexture, scale: 12f);    // Blue channel
material.SetTexture(3, snowTexture, scale: 15f);    // Alpha channel

// Set splat map (defines which textures appear where)
material.SplatMap = Content.Load<Texture2D>("Terrain/SplatMap");

terrain.Material = material;
```

---

## Large Terrain Systems

### Using Terrain Chunks

For large worlds, use terrain chunks with LOD:

```csharp
using Mono3DGameEngine.Terrain;
using System.Collections.Generic;

public class TerrainSystem
{
    private List<TerrainChunk> chunks = new List<TerrainChunk>();
    private float[] lodDistances = { 100f, 250f, 500f, 1000f };
    
    public void CreateChunkedTerrain(GraphicsDevice graphicsDevice, int chunksX, int chunksZ, 
        int chunkSize = 65)
    {
        for (int cz = 0; cz < chunksZ; cz++)
        {
            for (int cx = 0; cx < chunksX; cx++)
            {
                // Generate heightmap for this chunk
                float[,] heightMap = TerrainGenerator.GeneratePerlinNoise(
                    chunkSize, chunkSize,
                    scale: 50f,
                    seed: cx * 1000 + cz  // Different seed per chunk
                );
                
                // Calculate world position
                Vector3 worldPos = new Vector3(
                    cx * (chunkSize - 1) * 2f,
                    0f,
                    cz * (chunkSize - 1) * 2f
                );
                
                // Create chunk
                var chunk = new TerrainChunk(
                    graphicsDevice,
                    heightMap,
                    chunkPosition: new Vector2(cx, cz),
                    worldPosition: worldPos,
                    scale: new Vector3(2f, 30f, 2f)
                );
                
                chunks.Add(chunk);
            }
        }
    }
    
    public void Update(Vector3 cameraPosition)
    {
        // Update LOD based on camera distance
        foreach (var chunk in chunks)
        {
            chunk.UpdateLOD(cameraPosition, lodDistances);
            chunk.Update();
        }
    }
    
    public void Draw(Effect effect, Matrix world, Matrix view, Matrix projection)
    {
        foreach (var chunk in chunks)
        {
            chunk.Draw(effect, world, view, projection);
        }
    }
}
```

### Usage

```csharp
// In your game class
private TerrainSystem terrainSystem;

protected override void LoadContent()
{
    terrainSystem = new TerrainSystem();
    terrainSystem.CreateChunkedTerrain(GraphicsDevice, 
        chunksX: 10, 
        chunksZ: 10, 
        chunkSize: 65);
}

protected override void Update(GameTime gameTime)
{
    terrainSystem.Update(camera.Position);
}

protected override void Draw(GameTime gameTime)
{
    terrainSystem.Draw(terrainEffect, Matrix.Identity, camera.View, camera.Projection);
}
```

---

## Physics Integration

### Terrain Collider

```csharp
using Mono3DGameEngine.Terrain;

// Create collider for terrain
var terrainCollider = new TerrainCollider(terrain);

// Check if a point is above terrain
bool isAbove = terrainCollider.IsAboveTerrain(playerPosition, out float terrainHeight);

// Get distance to terrain
float distance = terrainCollider.GetDistanceToTerrain(playerPosition);

// Clamp player to terrain surface
Vector3 clampedPosition = terrainCollider.ClampToTerrain(playerPosition, offset: 2f);
```

### Raycasting

```csharp
// Create a ray from camera
Ray ray = new Ray(camera.Position, camera.Forward);

// Raycast against terrain
if (terrainCollider.Raycast(ray, out Vector3 hitPoint, maxDistance: 1000f))
{
    // Ray hit the terrain at hitPoint
    Debug.WriteLine($"Hit terrain at {hitPoint}");
}
```

### Character Controller Integration

```csharp
public class CharacterController
{
    private TerrainCollider terrainCollider;
    private Vector3 position;
    private float characterHeight = 2f;
    
    public void Update(GameTime gameTime)
    {
        // Apply gravity and movement...
        position += velocity * deltaTime;
        
        // Keep character on terrain
        if (terrainCollider.IsInBounds(position))
        {
            position = terrainCollider.ClampToTerrain(position, offset: characterHeight);
            
            // Align character with terrain normal
            Vector3 normal = terrainCollider.GetNormalAtWorldPosition(position.X, position.Z);
            // Use normal for character orientation...
        }
    }
}
```

### Collision Detection

```csharp
// Sphere collision
BoundingSphere sphere = new BoundingSphere(objectPosition, radius: 5f);
bool sphereCollides = terrainCollider.IntersectsSphere(sphere);

// Box collision
BoundingBox box = new BoundingBox(min, max);
bool boxCollides = terrainCollider.IntersectsBox(box);

// Project point onto terrain
Vector3 projectedPoint = terrainCollider.ProjectOntoTerrain(airbornePosition);
```

---

## Advanced Features

### Dynamic Terrain Modification

```csharp
// Modify terrain at runtime (e.g., for explosions, digging)
public void CreateCrater(Terrain terrain, Vector3 worldPosition, float radius, float depth)
{
    int width = terrain.Width;
    int height = terrain.Height;
    
    for (int z = 0; z < height; z++)
    {
        for (int x = 0; x < width; x++)
        {
            Vector3 pos = terrain.Position + new Vector3(
                x * terrain.Scale.X,
                terrain.GetHeight(x, z) * terrain.Scale.Y,
                z * terrain.Scale.Z
            );
            
            float distance = Vector2.Distance(
                new Vector2(pos.X, pos.Z),
                new Vector2(worldPosition.X, worldPosition.Z)
            );
            
            if (distance < radius)
            {
                // Apply crater effect
                float influence = 1f - (distance / radius);
                float currentHeight = terrain.GetHeight(x, z);
                float newHeight = currentHeight - (depth * influence);
                terrain.SetHeight(x, z, newHeight);
            }
        }
    }
    
    // Update the terrain mesh
    terrain.Update();
}
```

### Terrain-based Texture Generation

```csharp
// Generate a splat map based on terrain properties
public Texture2D GenerateSplatMap(Terrain terrain)
{
    int width = terrain.Width;
    int height = terrain.Height;
    
    Color[] splatData = new Color[width * height];
    
    for (int z = 0; z < height; z++)
    {
        for (int x = 0; x < width; x++)
        {
            float terrainHeight = terrain.GetHeight(x, z);
            Vector3 normal = terrain.GetNormal(x, z);
            float slope = 1f - normal.Y;
            
            // Determine texture weights based on height and slope
            float grassWeight = 0f;
            float rockWeight = 0f;
            float dirtWeight = 0f;
            float snowWeight = 0f;
            
            if (terrainHeight > 0.8f)
                snowWeight = 1f;  // High = snow
            else if (slope > 0.5f)
                rockWeight = 1f;  // Steep = rock
            else if (terrainHeight > 0.3f)
                grassWeight = 1f;  // Medium = grass
            else
                dirtWeight = 1f;  // Low = dirt
            
            // Store in RGBA channels
            splatData[z * width + x] = new Color(
                grassWeight,
                rockWeight,
                dirtWeight,
                snowWeight
            );
        }
    }
    
    var splatMap = new Texture2D(terrain.GraphicsDevice, width, height);
    splatMap.SetData(splatData);
    return splatMap;
}
```

### Terrain Utilities

```csharp
// Get terrain bounds
BoundingBox bounds = terrain.BoundingBox;

// Get terrain normal at position
Vector3 normal = terrain.GetNormal(x, z);

// Check if position is within terrain
bool inBounds = terrainCollider.IsInBounds(somePosition);
```

---

## Performance Tips

1. **Use appropriate terrain sizes**: Powers of 2 + 1 work best (33, 65, 129, 257, 513)
2. **LOD for large terrains**: Use TerrainChunk with LOD distances for better performance
3. **Texture splatting**: Use lower resolution splat maps when possible
4. **Chunk updates**: Only update terrain chunks that have been modified
5. **Culling**: Implement frustum culling for terrain chunks

## Example Shader (HLSL) for Texture Splatting

```hlsl
// TerrainShader.fx
float4x4 World;
float4x4 View;
float4x4 Projection;

texture SplatMap;
texture Texture0; // Grass
texture Texture1; // Rock
texture Texture2; // Dirt
texture Texture3; // Snow

float TextureScale0 = 10;
float TextureScale1 = 10;
float TextureScale2 = 10;
float TextureScale3 = 10;

sampler SplatSampler = sampler_state { Texture = (SplatMap); };
sampler Tex0Sampler = sampler_state { Texture = (Texture0); };
sampler Tex1Sampler = sampler_state { Texture = (Texture1); };
sampler Tex2Sampler = sampler_state { Texture = (Texture2); };
sampler Tex3Sampler = sampler_state { Texture = (Texture3); };

struct VertexShaderInput
{
    float4 Position : POSITION0;
    float3 Normal : NORMAL0;
    float2 TexCoord : TEXCOORD0;
};

struct VertexShaderOutput
{
    float4 Position : POSITION0;
    float2 TexCoord : TEXCOORD0;
    float3 Normal : TEXCOORD1;
};

VertexShaderOutput VertexShaderFunction(VertexShaderInput input)
{
    VertexShaderOutput output;
    float4 worldPosition = mul(input.Position, World);
    float4 viewPosition = mul(worldPosition, View);
    output.Position = mul(viewPosition, Projection);
    output.TexCoord = input.TexCoord;
    output.Normal = normalize(mul(input.Normal, (float3x3)World));
    return output;
}

float4 PixelShaderFunction(VertexShaderOutput input) : COLOR0
{
    // Sample splat map
    float4 splat = tex2D(SplatSampler, input.TexCoord);
    
    // Sample textures with tiling
    float4 tex0 = tex2D(Tex0Sampler, input.TexCoord * TextureScale0);
    float4 tex1 = tex2D(Tex1Sampler, input.TexCoord * TextureScale1);
    float4 tex2 = tex2D(Tex2Sampler, input.TexCoord * TextureScale2);
    float4 tex3 = tex2D(Tex3Sampler, input.TexCoord * TextureScale3);
    
    // Blend textures based on splat map
    float4 color = tex0 * splat.r + tex1 * splat.g + tex2 * splat.b + tex3 * splat.a;
    
    // Simple lighting
    float3 lightDir = normalize(float3(1, 1, -1));
    float ndotl = max(dot(input.Normal, lightDir), 0);
    color.rgb *= (0.3 + 0.7 * ndotl);
    
    return color;
}

technique TerrainTechnique
{
    pass Pass1
    {
        VertexShader = compile vs_3_0 VertexShaderFunction();
        PixelShader = compile ps_3_0 PixelShaderFunction();
    }
}
```

---

## Complete Example Game

```csharp
using Mono3DGameEngine.Terrain;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

public class TerrainDemo : Game
{
    private GraphicsDeviceManager graphics;
    private Terrain terrain;
    private TerrainCollider terrainCollider;
    private BasicEffect terrainEffect;
    private Camera camera;
    private Vector3 playerPosition;
    
    public TerrainDemo()
    {
        graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
    }
    
    protected override void LoadContent()
    {
        // Generate terrain
        float[,] heightMap = TerrainGenerator.GenerateIsland(257, 257, seed: 12345);
        
        terrain = new Terrain(GraphicsDevice, heightMap,
            position: new Vector3(-256f, 0f, -256f),
            scale: new Vector3(2f, 50f, 2f));
        
        terrainCollider = new TerrainCollider(terrain);
        
        // Setup rendering
        terrainEffect = new BasicEffect(GraphicsDevice)
        {
            EnableDefaultLighting = true,
            PreferPerPixelLighting = true,
            AmbientLightColor = new Vector3(0.3f),
            DiffuseColor = new Vector3(0.4f, 0.6f, 0.3f)
        };
        
        terrain.Material = new TerrainMaterial(terrainEffect);
        
        // Setup camera
        camera = new Camera(GraphicsDevice);
        playerPosition = new Vector3(0, 100, 0);
    }
    
    protected override void Update(GameTime gameTime)
    {
        float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
        
        // Simple movement
        var keyState = Keyboard.GetState();
        Vector3 movement = Vector3.Zero;
        
        if (keyState.IsKeyDown(Keys.W)) movement.Z -= 1;
        if (keyState.IsKeyDown(Keys.S)) movement.Z += 1;
        if (keyState.IsKeyDown(Keys.A)) movement.X -= 1;
        if (keyState.IsKeyDown(Keys.D)) movement.X += 1;
        
        if (movement != Vector3.Zero)
        {
            movement.Normalize();
            playerPosition += movement * 50f * deltaTime;
        }
        
        // Keep player on terrain
        playerPosition = terrainCollider.ClampToTerrain(playerPosition, offset: 5f);
        
        // Update camera
        camera.Position = playerPosition + new Vector3(0, 20, 30);
        camera.LookAt(playerPosition);
        
        terrain.Update();
        base.Update(gameTime);
    }
    
    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.CornflowerBlue);
        
        // Draw terrain
        terrain.Draw(Matrix.Identity, camera.View, camera.Projection);
        
        base.Draw(gameTime);
    }
}
```

---

## Next Steps

- Explore custom shader development for advanced terrain rendering
- Implement vegetation placement based on terrain properties
- Add water planes and reflections
- Create terrain editing tools
- Implement GPU-based terrain tessellation for ultra-detailed landscapes

For more information, see the [API Reference](API_REFERENCE.md) and [Framework Summary](FRAMEWORK_SUMMARY.md).
