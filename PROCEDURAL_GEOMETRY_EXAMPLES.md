# Procedural Geometry Plugin - Examples

## Overview

The Procedural Geometry Plugin allows real-time mesh deformation and manipulation for dynamic visual effects during gameplay. Create waves, twists, explosions, ripples, and more!

## Quick Start

```csharp
using Mono3DGameEngine.Plugins;
using Mono3DGameEngine.Plugins.Examples;

// Load the plugin
pluginManager.LoadPlugin(typeof(ProceduralGeometryPlugin));
pluginManager.InitializePlugins();

// Get the service
var procGeo = pluginManager.GetPlugin("procedural-geometry");
var plugin = procGeo.Instance as ProceduralGeometryPlugin;
```

## Available Effects

### 1. Wave Effect
Creates sine wave deformations across the mesh.

```csharp
// Create a geometry manipulator from your mesh
var vertices = myMesh.Vertices;
var indices = myMesh.Indices;
var manipulator = plugin.CreateManipulator("myObject", vertices, indices);

// Add wave effect
var effect = plugin.AddEffect("myObject", EffectType.Wave, new Dictionary<string, object>
{
    { "Frequency", 2f },      // How many waves
    { "Amplitude", 0.5f },    // Wave height
    { "Direction", Vector3.Up } // Wave direction
});

// Get updated vertices
var deformedVertices = manipulator.Vertices;
```

### 2. Twist Effect
Twists the mesh around an axis.

```csharp
plugin.AddEffect("myObject", EffectType.Twist, new Dictionary<string, object>
{
    { "Amount", 1f },           // Twist strength
    { "Axis", Vector3.Up }      // Twist axis
}, duration: 5f);  // Auto-stop after 5 seconds
```

### 3. Ripple Effect
Creates radial ripples from a center point (like water).

```csharp
plugin.AddEffect("waterPlane", EffectType.Ripple, new Dictionary<string, object>
{
    { "Frequency", 5f },        // Ripple frequency
    { "Amplitude", 0.3f },      // Ripple height
    { "Center", Vector3.Zero }  // Ripple origin
});
```

### 4. Inflate/Deflate Effect
Pulsing inflation effect.

```csharp
plugin.AddEffect("sphere", EffectType.Inflate, new Dictionary<string, object>
{
    { "Amount", 1f },           // Inflation amount
    { "Center", Vector3.Zero }  // Center point
});
```

### 5. Bend Effect
Bends the mesh in a direction.

```csharp
plugin.AddEffect("tree", EffectType.Bend, new Dictionary<string, object>
{
    { "Amount", 0.5f },         // Bend strength
    { "Direction", Vector3.Right } // Bend direction
});
```

### 6. Noise Displacement
Applies perlin noise for organic deformation.

```csharp
plugin.AddEffect("terrain", EffectType.Noise, new Dictionary<string, object>
{
    { "Scale", 1f },   // Noise scale
    { "Speed", 1f }    // Animation speed
});
```

### 7. Pulse Effect
Uniform scale pulsing.

```csharp
plugin.AddEffect("heart", EffectType.Pulse, new Dictionary<string, object>
{
    { "Frequency", 2f },  // Beats per second
    { "Amount", 0.2f }    // Pulse strength
});
```

### 8. Explode Effect
Vertices move away from center.

```csharp
plugin.AddEffect("explosion", EffectType.Explode, new Dictionary<string, object>
{
    { "Amount", 1f },           // Explosion speed
    { "Center", Vector3.Zero }  // Explosion center
}, duration: 2f);
```

## Complete Game Example

```csharp
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Mono3DGameEngine.Plugins;
using Mono3DGameEngine.Plugins.Examples;

public class ProceduralGeometryDemo : Game
{
    private GraphicsDeviceManager graphics;
    private PluginManager pluginManager;
    private ProceduralGeometryPlugin geoPlugin;
    
    // Mesh data
    private GeometryManipulator sphereManipulator;
    private GeometryManipulator planeManipulator;
    private VertexBuffer vertexBuffer;
    private IndexBuffer indexBuffer;
    private BasicEffect effect;
    
    protected override void Initialize()
    {
        base.Initialize();
        
        // Initialize plugin system
        pluginManager = new PluginManager();
        pluginManager.LoadPlugin(typeof(ProceduralGeometryPlugin));
        pluginManager.InitializePlugins();
        
        var plugin = pluginManager.GetPlugin("procedural-geometry");
        geoPlugin = plugin.Instance as ProceduralGeometryPlugin;
        
        // Create meshes
        CreateSphere();
        CreateWaterPlane();
        
        // Setup effects
        SetupEffects();
    }
    
    private void CreateSphere()
    {
        // Create a sphere mesh (simplified example)
        var vertices = GenerateSphereVertices(1f, 32, 32);
        var indices = GenerateSphereIndices(32, 32);
        
        sphereManipulator = geoPlugin.CreateManipulator("sphere", vertices, indices);
    }
    
    private void CreateWaterPlane()
    {
        // Create a plane mesh
        var vertices = GeneratePlaneVertices(10f, 10f, 50, 50);
        var indices = GeneratePlaneIndices(50, 50);
        
        planeManipulator = geoPlugin.CreateManipulator("water", vertices, indices);
    }
    
    private void SetupEffects()
    {
        // Pulsing sphere
        geoPlugin.AddEffect("sphere", EffectType.Pulse, new Dictionary<string, object>
        {
            { "Frequency", 2f },
            { "Amount", 0.15f }
        });
        
        // Water ripples
        geoPlugin.AddEffect("water", EffectType.Ripple, new Dictionary<string, object>
        {
            { "Frequency", 3f },
            { "Amplitude", 0.2f },
            { "Center", new Vector3(0, 0, 0) }
        });
        
        // Add wave on top of ripple
        geoPlugin.AddEffect("water", EffectType.Wave, new Dictionary<string, object>
        {
            { "Frequency", 1f },
            { "Amplitude", 0.1f },
            { "Direction", Vector3.Forward }
        });
    }
    
    protected override void Update(GameTime gameTime)
    {
        float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
        
        // Update plugin (applies all effects)
        pluginManager.UpdatePlugins(deltaTime);
        
        // Update vertex buffers with deformed geometry
        UpdateVertexBuffers();
        
        base.Update(gameTime);
    }
    
    private void UpdateVertexBuffers()
    {
        // Update sphere
        if (sphereManipulator != null)
        {
            var vertices = sphereManipulator.Vertices;
            // Update your vertex buffer with deformed vertices
        }
        
        // Update water plane
        if (planeManipulator != null)
        {
            var vertices = planeManipulator.Vertices;
            // Update your vertex buffer with deformed vertices
        }
    }
    
    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.CornflowerBlue);
        
        // Render your deformed meshes
        // ... rendering code ...
        
        base.Draw(gameTime);
    }
    
    // Helper methods to generate geometry
    private VertexPositionNormalTexture[] GenerateSphereVertices(float radius, int segments, int rings)
    {
        var vertices = new List<VertexPositionNormalTexture>();
        
        for (int ring = 0; ring <= rings; ring++)
        {
            float phi = MathHelper.Pi * ring / rings;
            for (int segment = 0; segment <= segments; segment++)
            {
                float theta = MathHelper.TwoPi * segment / segments;
                
                float x = radius * (float)(Math.Sin(phi) * Math.Cos(theta));
                float y = radius * (float)Math.Cos(phi);
                float z = radius * (float)(Math.Sin(phi) * Math.Sin(theta));
                
                Vector3 position = new Vector3(x, y, z);
                Vector3 normal = Vector3.Normalize(position);
                Vector2 texCoord = new Vector2((float)segment / segments, (float)ring / rings);
                
                vertices.Add(new VertexPositionNormalTexture(position, normal, texCoord));
            }
        }
        
        return vertices.ToArray();
    }
    
    private int[] GenerateSphereIndices(int segments, int rings)
    {
        var indices = new List<int>();
        
        for (int ring = 0; ring < rings; ring++)
        {
            for (int segment = 0; segment < segments; segment++)
            {
                int current = ring * (segments + 1) + segment;
                int next = current + segments + 1;
                
                indices.Add(current);
                indices.Add(next);
                indices.Add(current + 1);
                
                indices.Add(current + 1);
                indices.Add(next);
                indices.Add(next + 1);
            }
        }
        
        return indices.ToArray();
    }
    
    private VertexPositionNormalTexture[] GeneratePlaneVertices(float width, float depth, int xSegments, int zSegments)
    {
        var vertices = new List<VertexPositionNormalTexture>();
        
        for (int z = 0; z <= zSegments; z++)
        {
            for (int x = 0; x <= xSegments; x++)
            {
                float xPos = (x / (float)xSegments - 0.5f) * width;
                float zPos = (z / (float)zSegments - 0.5f) * depth;
                
                Vector3 position = new Vector3(xPos, 0, zPos);
                Vector3 normal = Vector3.Up;
                Vector2 texCoord = new Vector2(x / (float)xSegments, z / (float)zSegments);
                
                vertices.Add(new VertexPositionNormalTexture(position, normal, texCoord));
            }
        }
        
        return vertices.ToArray();
    }
    
    private int[] GeneratePlaneIndices(int xSegments, int zSegments)
    {
        var indices = new List<int>();
        
        for (int z = 0; z < zSegments; z++)
        {
            for (int x = 0; x < xSegments; x++)
            {
                int topLeft = z * (xSegments + 1) + x;
                int topRight = topLeft + 1;
                int bottomLeft = (z + 1) * (xSegments + 1) + x;
                int bottomRight = bottomLeft + 1;
                
                indices.Add(topLeft);
                indices.Add(bottomLeft);
                indices.Add(topRight);
                
                indices.Add(topRight);
                indices.Add(bottomLeft);
                indices.Add(bottomRight);
            }
        }
        
        return indices.ToArray();
    }
}
```

## Effect Combinations

You can apply multiple effects to the same object:

```csharp
// Pulsing + Twisting sphere
geoPlugin.AddEffect("sphere", EffectType.Pulse, new Dictionary<string, object>
{
    { "Frequency", 2f },
    { "Amount", 0.1f }
});

geoPlugin.AddEffect("sphere", EffectType.Twist, new Dictionary<string, object>
{
    { "Amount", 0.5f },
    { "Axis", Vector3.Up }
});
```

## Temporary Effects

Use duration for one-shot effects:

```csharp
// Explosion that lasts 2 seconds
geoPlugin.AddEffect("debris", EffectType.Explode, new Dictionary<string, object>
{
    { "Amount", 2f },
    { "Center", explosionPosition }
}, duration: 2f);
```

## Dynamic Effect Control

```csharp
// Create effect and modify parameters
var waveEffect = geoPlugin.AddEffect("flag", EffectType.Wave, new Dictionary<string, object>
{
    { "Frequency", 2f },
    { "Amplitude", 0.3f },
    { "Direction", Vector3.Right }
});

// Later, modify parameters based on wind
waveEffect.SetParameter("Amplitude", windStrength * 0.5f);

// Remove specific effect
geoPlugin.RemoveEffect(waveEffect);

// Remove all effects from object
geoPlugin.RemoveAllEffects("flag");
```

## Use Cases

### 1. Water/Liquid Effects
```csharp
// Realistic water surface
geoPlugin.AddEffect("ocean", EffectType.Wave);
geoPlugin.AddEffect("ocean", EffectType.Ripple);
```

### 2. Organic Animations
```csharp
// Breathing creature
geoPlugin.AddEffect("creature", EffectType.Pulse, new Dictionary<string, object>
{
    { "Frequency", 0.5f },  // Slow breathing
    { "Amount", 0.05f }
});
```

### 3. Magic/Energy Effects
```csharp
// Magical swirl
geoPlugin.AddEffect("magicOrb", EffectType.Twist);
geoPlugin.AddEffect("magicOrb", EffectType.Pulse);
```

### 4. Damage/Impact Effects
```csharp
// Hit by weapon
geoPlugin.AddEffect("enemy", EffectType.Ripple, new Dictionary<string, object>
{
    { "Center", hitPosition },
    { "Frequency", 10f },
    { "Amplitude", 0.2f }
}, duration: 0.5f);
```

### 5. Environmental Effects
```csharp
// Wind blowing grass/trees
geoPlugin.AddEffect("grass", EffectType.Wave, new Dictionary<string, object>
{
    { "Direction", windDirection },
    { "Amplitude", windStrength }
});

geoPlugin.AddEffect("grass", EffectType.Noise, new Dictionary<string, object>
{
    { "Scale", 2f },
    { "Speed", 0.5f }
});
```

### 6. Portal/Teleport Effects
```csharp
// Swirling portal
geoPlugin.AddEffect("portal", EffectType.Twist, new Dictionary<string, object>
{
    { "Amount", 2f },
    { "Axis", Vector3.Forward }
});
```

### 7. Explosion Effects
```csharp
// Debris explosion
foreach (var debris in debrisPieces)
{
    geoPlugin.AddEffect(debris.Id, EffectType.Explode, new Dictionary<string, object>
    {
        { "Amount", Random.Range(1f, 3f) },
        { "Center", explosionCenter }
    }, duration: 3f);
}
```

## Performance Tips

1. **Reuse Manipulators**: Create once, reuse for multiple effects
2. **Limit Vertex Count**: Lower poly meshes deform faster
3. **Use Duration**: Remove effects when not needed
4. **Combine Effects Wisely**: Too many effects can impact performance
5. **Update Frequency**: Consider updating deformations every few frames for distant objects

## Advanced: Custom Manual Deformation

```csharp
var manipulator = geoPlugin.GetManipulator("customObject");

// Manually modify vertices
for (int i = 0; i < manipulator.VertexCount; i++)
{
    Vector3 original = manipulator.GetOriginalVertex(i);
    Vector3 modified = original + customDeformation;
    manipulator.SetVertex(i, modified);
}

// Update mesh with new vertices
manipulator.UpdateMesh();

// Get updated vertices for rendering
var deformedVertices = manipulator.Vertices;
```

## Integration with Other Systems

### With Particle System
```csharp
// Deform mesh, spawn particles at vertices
var manipulator = geoPlugin.GetManipulator("explosion");
foreach (var vertex in manipulator.Vertices)
{
    particleSystem.Emit(vertex.Position, 10);
}
```

### With Physics
```csharp
// Update collision mesh after deformation
var manipulator = geoPlugin.GetManipulator("deformableTerrain");
UpdatePhysicsCollider(manipulator.Vertices, manipulator.Indices);
```

## Summary

The Procedural Geometry Plugin provides:
- ✅ 8 built-in effect types
- ✅ Real-time mesh deformation
- ✅ Effect stacking/combination
- ✅ Automatic normal recalculation
- ✅ Temporary and infinite effects
- ✅ Parameter customization
- ✅ Manual vertex manipulation

Perfect for creating dynamic, living game worlds!
