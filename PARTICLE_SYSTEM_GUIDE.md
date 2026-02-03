# Particle System Guide

## Overview

The Mono3DGameEngine particle system provides a powerful and flexible framework for creating stunning visual effects like fire, smoke, explosions, magic spells, weather effects, and more. The system is designed to be easy to use while offering advanced customization options.

## Key Features

- **Billboard rendering** - Particles always face the camera
- **Rich particle properties** - Position, velocity, color, size, rotation, lifetime
- **Multiple emission shapes** - Point, sphere, hemisphere, box, circle, cone
- **Particle modifiers** - Wind, drag, attractors, vortexes, boundaries, turbulence
- **Pre-configured effects** - Fire, smoke, explosions, rain, snow, magic, and more
- **Efficient rendering** - Optimized for thousands of particles
- **Easy integration** - Works with BasicEffect or custom shaders

## Table of Contents

1. [Quick Start](#quick-start)
2. [Basic Usage](#basic-usage)
3. [Particle Emitters](#particle-emitters)
4. [Pre-configured Effects](#pre-configured-effects)
5. [Particle Modifiers](#particle-modifiers)
6. [Custom Effects](#custom-effects)
7. [Advanced Techniques](#advanced-techniques)
8. [Performance Tips](#performance-tips)

---

## Quick Start

### Minimal Example

```csharp
using Mono3DGameEngine.Particles;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

public class MyGame : Game
{
    private ParticleSystem particleSystem;
    private ParticleEmitter fireEmitter;
    
    protected override void LoadContent()
    {
        // Create particle system
        particleSystem = new ParticleSystem(GraphicsDevice);
        
        // Add a fire effect
        var fireSettings = ParticleEffects.CreateFire();
        fireSettings.Position = new Vector3(0, 0, 0);
        fireEmitter = particleSystem.AddEmitter(fireSettings);
    }
    
    protected override void Update(GameTime gameTime)
    {
        float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
        particleSystem.Update(deltaTime);
        base.Update(gameTime);
    }
    
    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.Black);
        particleSystem.Draw(camera.View, camera.Projection);
        base.Draw(gameTime);
    }
    
    protected override void UnloadContent()
    {
        particleSystem?.Dispose();
    }
}
```

---

## Basic Usage

### Creating a Particle System

```csharp
// Basic particle system with default texture
var particleSystem = new ParticleSystem(GraphicsDevice);

// With custom effect
var customEffect = Content.Load<Effect>("Effects/ParticleEffect");
var particleSystem = new ParticleSystem(GraphicsDevice, customEffect);

// With custom particle texture
var particleTexture = Content.Load<Texture2D>("Textures/Particle");
var particleSystem = new ParticleSystem(GraphicsDevice, null, particleTexture);
```

### Setting Blend Modes

```csharp
// Additive blending (default, good for fire/glow effects)
particleSystem.BlendState = BlendState.Additive;

// Alpha blending (good for smoke/fog)
particleSystem.BlendState = BlendState.AlphaBlend;

// No blending
particleSystem.BlendState = BlendState.Opaque;
```

### Basic Update and Draw Loop

```csharp
protected override void Update(GameTime gameTime)
{
    float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
    particleSystem.Update(deltaTime);
}

protected override void Draw(GameTime gameTime)
{
    particleSystem.Draw(camera.View, camera.Projection);
}
```

---

## Particle Emitters

### Creating Custom Emitter Settings

```csharp
var settings = new ParticleEmitterSettings
{
    // Position
    Position = new Vector3(0, 10, 0),
    
    // Emission
    EmissionRate = 50f,        // Particles per second
    MaxParticles = 500,        // Maximum active particles
    Looping = true,            // Continuously emit
    Duration = -1f,            // -1 = infinite
    
    // Velocity range
    MinVelocity = new Vector3(-2, 3, -2),
    MaxVelocity = new Vector3(2, 6, 2),
    
    // Lifetime
    MinLifetime = 1.0f,
    MaxLifetime = 2.0f,
    
    // Size
    MinSize = 0.5f,
    MaxSize = 1.5f,
    MinEndSize = 0.1f,
    MaxEndSize = 0.3f,
    
    // Color
    MinStartColor = Color.Yellow,
    MaxStartColor = Color.Orange,
    MinEndColor = new Color(255, 0, 0, 0),
    MaxEndColor = new Color(100, 0, 0, 0),
    
    // Rotation
    MinRotationSpeed = -1f,
    MaxRotationSpeed = 1f,
    
    // Emission shape
    Shape = EmissionShape.Sphere,
    ShapeRadius = 1.0f,
    
    // Physics
    Gravity = new Vector3(0, -9.8f, 0)
};

var emitter = particleSystem.AddEmitter(settings);
```

### Emission Shapes

```csharp
// Point - Emit from a single point
settings.Shape = EmissionShape.Point;

// Sphere - Emit from within a sphere
settings.Shape = EmissionShape.Sphere;
settings.ShapeRadius = 2.0f;

// Hemisphere - Emit from upper half of sphere
settings.Shape = EmissionShape.Hemisphere;
settings.ShapeRadius = 2.0f;

// Box - Emit from within a box
settings.Shape = EmissionShape.Box;
settings.ShapeSize = new Vector3(5, 2, 5);

// Circle - Emit from a flat circle
settings.Shape = EmissionShape.Circle;
settings.ShapeRadius = 3.0f;

// Cone - Emit in a cone shape
settings.Shape = EmissionShape.Cone;
settings.ShapeRadius = 2.0f;
settings.ShapeSize = new Vector3(0, 5, 0); // Y = height
```

### Controlling Emitters

```csharp
// Start/stop emission
emitter.Play();
emitter.Stop();

// Check if emitting
bool active = emitter.IsActive;

// Clear all particles
emitter.Clear();

// Move emitter
emitter.Position = new Vector3(10, 5, 0);

// Get active particle count
int count = emitter.ActiveParticleCount;
```

### One-Shot Effects (Explosions, Impacts)

```csharp
var explosionSettings = ParticleEffects.CreateExplosion();
explosionSettings.Position = impactPoint;
explosionSettings.Looping = false;
explosionSettings.Duration = 0.1f; // Brief burst

var explosion = particleSystem.AddEmitter(explosionSettings);
// Emitter will stop automatically after duration
```

---

## Pre-configured Effects

The particle system includes ready-to-use effects:

### Fire

```csharp
var settings = ParticleEffects.CreateFire();
settings.Position = torchPosition;
var fire = particleSystem.AddEmitter(settings);
```

### Smoke

```csharp
var settings = ParticleEffects.CreateSmoke();
settings.Position = chimneyPosition;
var smoke = particleSystem.AddEmitter(settings);
```

### Explosion

```csharp
var settings = ParticleEffects.CreateExplosion();
settings.Position = explosionPoint;
var explosion = particleSystem.AddEmitter(settings);
```

### Magic Sparkles

```csharp
var settings = ParticleEffects.CreateSparkles();
settings.Position = wandTip;
var sparkles = particleSystem.AddEmitter(settings);
```

### Weather Effects

```csharp
// Rain
var rain = ParticleEffects.CreateRain();
rain.Position = new Vector3(0, 50, 0);
particleSystem.AddEmitter(rain);

// Snow
var snow = ParticleEffects.CreateSnow();
snow.Position = new Vector3(0, 50, 0);
particleSystem.AddEmitter(snow);
```

### Other Effects

```csharp
// Healing effect
var healing = particleSystem.AddEmitter(ParticleEffects.CreateHealing());

// Poison/toxic effect
var poison = particleSystem.AddEmitter(ParticleEffects.CreatePoison());

// Steam
var steam = particleSystem.AddEmitter(ParticleEffects.CreateSteam());

// Dust cloud
var dust = particleSystem.AddEmitter(ParticleEffects.CreateDust());

// Water splash
var splash = particleSystem.AddEmitter(ParticleEffects.CreateWaterSplash());
```

---

## Particle Modifiers

Modifiers add dynamic behavior to particles after emission.

### Wind

```csharp
var wind = new WindModifier(
    direction: new Vector3(1, 0, 0),  // Wind direction
    strength: 2.0f,                    // Wind force
    turbulence: 0.5f                   // Randomness
);
particleSystem.AddModifier(wind);
```

### Drag (Air Resistance)

```csharp
var drag = new DragModifier(dragCoefficient: 0.5f);
particleSystem.AddModifier(drag);
```

### Attractors/Repellers

```csharp
// Attract particles to a point
var attractor = new AttractorModifier(
    position: new Vector3(0, 10, 0),
    strength: 10.0f,        // Positive = attract, negative = repel
    maxDistance: 20.0f
);
particleSystem.AddModifier(attractor);

// Repel particles from a point
var repeller = new AttractorModifier(
    position: explosionCenter,
    strength: -50.0f,       // Negative strength repels
    maxDistance: 10.0f
);
particleSystem.AddModifier(repeller);
```

### Vortex (Tornado/Whirlpool)

```csharp
var vortex = new VortexModifier(
    position: new Vector3(0, 0, 0),
    axis: Vector3.Up,           // Rotation axis
    strength: 5.0f,             // Spin speed
    inwardPull: 2.0f            // Pull toward center
);
particleSystem.AddModifier(vortex);
```

### Boundaries

```csharp
// Spherical boundary - particles bounce inside
var sphereBoundary = new SphericalBoundaryModifier(
    center: Vector3.Zero,
    radius: 10.0f,
    bounciness: 0.5f
);
particleSystem.AddModifier(sphereBoundary);

// Box boundary - particles bounce inside box
var boxBoundary = new BoxBoundaryModifier(
    bounds: new BoundingBox(new Vector3(-10, 0, -10), new Vector3(10, 20, 10)),
    bounciness: 0.3f
);
particleSystem.AddModifier(boxBoundary);

// Kill boundary - particles die when leaving area
var killBoundary = new KillBoundaryModifier(
    bounds: new BoundingBox(new Vector3(-50, -10, -50), new Vector3(50, 50, 50))
);
particleSystem.AddModifier(killBoundary);
```

### Turbulence

```csharp
var turbulence = new TurbulenceModifier(
    strength: 1.0f,
    frequency: 2.0f
);
particleSystem.AddModifier(turbulence);
```

### Velocity-Based Color

```csharp
var velocityColor = new VelocityColorModifier(
    slowColor: Color.Blue,
    fastColor: Color.Red,
    minSpeed: 0f,
    maxSpeed: 10f
);
particleSystem.AddModifier(velocityColor);
```

### Orbital Motion

```csharp
var orbital = new OrbitalModifier(
    center: new Vector3(0, 5, 0),
    orbitSpeed: 3.0f,
    orbitAxis: Vector3.Up
);
particleSystem.AddModifier(orbital);
```

### Enabling/Disabling Modifiers

```csharp
// Disable a modifier temporarily
windModifier.IsEnabled = false;

// Re-enable it
windModifier.IsEnabled = true;

// Remove completely
particleSystem.RemoveModifier(windModifier);
```

---

## Custom Effects

### Creating a Campfire

```csharp
public ParticleEmitter CreateCampfire(Vector3 position)
{
    var fireSettings = ParticleEffects.CreateFire();
    fireSettings.Position = position;
    fireSettings.ShapeRadius = 0.8f;
    var fire = particleSystem.AddEmitter(fireSettings);
    
    var smokeSettings = ParticleEffects.CreateSmoke();
    smokeSettings.Position = position + new Vector3(0, 0.5f, 0);
    smokeSettings.EmissionRate = 10f;
    var smoke = particleSystem.AddEmitter(smokeSettings);
    
    // Add slight wind
    var wind = new WindModifier(new Vector3(0.5f, 0, 0), 0.5f, 0.2f);
    particleSystem.AddModifier(wind);
    
    return fire;
}
```

### Magical Portal Effect

```csharp
public void CreateMagicPortal(Vector3 position)
{
    // Swirling particles
    var portalSettings = ParticleEffects.CreateSparkles();
    portalSettings.Position = position;
    portalSettings.Shape = EmissionShape.Circle;
    portalSettings.ShapeRadius = 3.0f;
    portalSettings.EmissionRate = 100f;
    portalSettings.MinStartColor = new Color(100, 100, 255, 255);
    portalSettings.MaxStartColor = new Color(200, 100, 255, 255);
    particleSystem.AddEmitter(portalSettings);
    
    // Add vortex effect
    var vortex = new VortexModifier(position, Vector3.Up, 5.0f, 1.0f);
    particleSystem.AddModifier(vortex);
}
```

### Torch Effect

```csharp
public void CreateTorch(Vector3 position)
{
    // Main flame
    var flame = ParticleEffects.CreateFire();
    flame.Position = position;
    flame.EmissionRate = 30f;
    flame.ShapeRadius = 0.2f;
    flame.MinVelocity = new Vector3(-0.2f, 1f, -0.2f);
    flame.MaxVelocity = new Vector3(0.2f, 2f, 0.2f);
    particleSystem.AddEmitter(flame);
    
    // Rising smoke
    var smoke = ParticleEffects.CreateSmoke();
    smoke.Position = position + new Vector3(0, 0.3f, 0);
    smoke.EmissionRate = 5f;
    smoke.ShapeRadius = 0.1f;
    particleSystem.AddEmitter(smoke);
}
```

### Waterfall Effect

```csharp
public void CreateWaterfall(Vector3 topPosition, float width)
{
    var settings = new ParticleEmitterSettings
    {
        Position = topPosition,
        EmissionRate = 200f,
        MaxParticles = 1000,
        
        Shape = EmissionShape.Box,
        ShapeSize = new Vector3(width, 0.1f, 0.5f),
        
        MinVelocity = new Vector3(-0.5f, -5f, -0.5f),
        MaxVelocity = new Vector3(0.5f, -3f, 0.5f),
        
        MinLifetime = 2f,
        MaxLifetime = 4f,
        
        MinSize = 0.3f,
        MaxSize = 0.5f,
        
        MinStartColor = new Color(150, 200, 255, 200),
        MaxStartColor = new Color(180, 220, 255, 255),
        MinEndColor = new Color(100, 150, 255, 0),
        MaxEndColor = new Color(150, 200, 255, 100),
        
        Gravity = new Vector3(0, -15f, 0)
    };
    
    particleSystem.AddEmitter(settings);
}
```

### Trail Effect (Following Object)

```csharp
private ParticleEmitter trailEmitter;

public void CreateTrail()
{
    var trailSettings = new ParticleEmitterSettings
    {
        EmissionRate = 50f,
        MaxParticles = 200,
        
        MinVelocity = Vector3.Zero,
        MaxVelocity = new Vector3(0.5f, 0.5f, 0.5f),
        
        MinLifetime = 0.5f,
        MaxLifetime = 1.0f,
        
        MinSize = 0.3f,
        MaxSize = 0.5f,
        MinEndSize = 0.05f,
        MaxEndSize = 0.1f,
        
        MinStartColor = new Color(255, 100, 0, 255),
        MaxStartColor = new Color(255, 200, 0, 255),
        MinEndColor = new Color(255, 0, 0, 0),
        MaxEndColor = new Color(200, 0, 0, 0),
        
        Gravity = Vector3.Zero
    };
    
    trailEmitter = particleSystem.AddEmitter(trailSettings);
}

public void Update(Vector3 objectPosition)
{
    // Update trail position to follow object
    trailEmitter.Position = objectPosition;
}
```

---

## Advanced Techniques

### Combining Multiple Effects

```csharp
public class ExplosionEffect
{
    private ParticleSystem particleSystem;
    private List<ParticleEmitter> emitters = new List<ParticleEmitter>();
    
    public void Trigger(Vector3 position)
    {
        // Main explosion
        var explosion = ParticleEffects.CreateExplosion();
        explosion.Position = position;
        emitters.Add(particleSystem.AddEmitter(explosion));
        
        // Flash
        var flash = ParticleEffects.CreateSparkles();
        flash.Position = position;
        flash.EmissionRate = 500f;
        flash.Duration = 0.05f;
        flash.Looping = false;
        emitters.Add(particleSystem.AddEmitter(flash));
        
        // Rising smoke
        var smoke = ParticleEffects.CreateSmoke();
        smoke.Position = position;
        smoke.Duration = 1f;
        smoke.Looping = false;
        emitters.Add(particleSystem.AddEmitter(smoke));
        
        // Shockwave (repeller)
        var shockwave = new AttractorModifier(position, -100f, 15f);
        particleSystem.AddModifier(shockwave);
    }
}
```

### Dynamic Effect Scaling

```csharp
public void ScaleEffect(ParticleEmitter emitter, float scale)
{
    emitter.Settings.MinSize *= scale;
    emitter.Settings.MaxSize *= scale;
    emitter.Settings.MinEndSize *= scale;
    emitter.Settings.MaxEndSize *= scale;
    emitter.Settings.ShapeRadius *= scale;
    emitter.Settings.EmissionRate *= scale;
}
```

### Particle Pooling (Reusing Emitters)

```csharp
public class ParticleEffectPool
{
    private Dictionary<string, List<ParticleEmitter>> pool;
    private ParticleSystem particleSystem;
    
    public ParticleEmitter GetEffect(string effectName, Vector3 position)
    {
        if (!pool.ContainsKey(effectName))
            pool[effectName] = new List<ParticleEmitter>();
        
        // Find inactive emitter
        foreach (var emitter in pool[effectName])
        {
            if (!emitter.IsActive && emitter.ActiveParticleCount == 0)
            {
                emitter.Position = position;
                emitter.Play();
                return emitter;
            }
        }
        
        // Create new if none available
        var settings = GetSettingsForEffect(effectName);
        settings.Position = position;
        var newEmitter = particleSystem.AddEmitter(settings);
        pool[effectName].Add(newEmitter);
        return newEmitter;
    }
}
```

---

## Performance Tips

### Optimization Guidelines

1. **Limit particle count**: Use `MaxParticles` wisely
   ```csharp
   settings.MaxParticles = 500; // Don't go crazy with thousands
   ```

2. **Use appropriate emission rates**:
   ```csharp
   settings.EmissionRate = 50f; // 50 particles/second is usually enough
   ```

3. **Short lifetimes for dense effects**:
   ```csharp
   settings.MaxLifetime = 2f; // Shorter = fewer active particles
   ```

4. **Disable when not visible**:
   ```csharp
   if (Vector3.Distance(emitter.Position, camera.Position) > 100f)
       emitter.Stop();
   else
       emitter.Play();
   ```

5. **Remove finished one-shot effects**:
   ```csharp
   if (!explosion.IsActive && explosion.ActiveParticleCount == 0)
   {
       particleSystem.RemoveEmitter(explosion);
   }
   ```

6. **Use simpler blend states when possible**:
   ```csharp
   // Additive is faster than AlphaBlend
   particleSystem.BlendState = BlendState.Additive;
   ```

7. **Reduce modifier count**: Too many modifiers can slow things down
   ```csharp
   // Only add modifiers when necessary
   // Remove them when done
   particleSystem.RemoveModifier(tempModifier);
   ```

### Batching Similar Effects

```csharp
// Instead of many small emitters, use one with higher emission rate
var fireSettings = ParticleEffects.CreateFire();
fireSettings.EmissionRate = 100f; // One emitter
// Better than 10 emitters with 10f each
```

---

## Complete Examples

### Example 1: Interactive Torch System

```csharp
public class TorchSystem
{
    private ParticleSystem particleSystem;
    private Dictionary<int, TorchData> torches;
    
    private class TorchData
    {
        public ParticleEmitter Fire;
        public ParticleEmitter Smoke;
        public bool IsLit;
    }
    
    public TorchSystem(ParticleSystem particleSystem)
    {
        this.particleSystem = particleSystem;
        this.torches = new Dictionary<int, TorchData>();
    }
    
    public int AddTorch(Vector3 position, bool lit = true)
    {
        int id = torches.Count;
        
        var fire = ParticleEffects.CreateFire();
        fire.Position = position;
        fire.EmissionRate = 30f;
        fire.ShapeRadius = 0.2f;
        var fireEmitter = particleSystem.AddEmitter(fire);
        
        var smoke = ParticleEffects.CreateSmoke();
        smoke.Position = position + new Vector3(0, 0.3f, 0);
        smoke.EmissionRate = 5f;
        var smokeEmitter = particleSystem.AddEmitter(smoke);
        
        torches[id] = new TorchData
        {
            Fire = fireEmitter,
            Smoke = smokeEmitter,
            IsLit = lit
        };
        
        if (!lit)
        {
            fireEmitter.Stop();
            smokeEmitter.Stop();
        }
        
        return id;
    }
    
    public void LightTorch(int id)
    {
        if (torches.TryGetValue(id, out var torch))
        {
            torch.Fire.Play();
            torch.Smoke.Play();
            torch.IsLit = true;
        }
    }
    
    public void ExtinguishTorch(int id)
    {
        if (torches.TryGetValue(id, out var torch))
        {
            torch.Fire.Stop();
            torch.IsLit = false;
            // Keep smoke for a bit
        }
    }
}
```

### Example 2: Weather System

```csharp
public class WeatherSystem
{
    private ParticleSystem particleSystem;
    private ParticleEmitter weatherEmitter;
    private WeatherType currentWeather;
    
    public enum WeatherType { Clear, Rain, Snow }
    
    public WeatherSystem(ParticleSystem particleSystem)
    {
        this.particleSystem = particleSystem;
    }
    
    public void SetWeather(WeatherType weather, Vector3 centerPosition)
    {
        // Remove old weather
        if (weatherEmitter != null)
        {
            particleSystem.RemoveEmitter(weatherEmitter);
        }
        
        currentWeather = weather;
        
        switch (weather)
        {
            case WeatherType.Rain:
                var rain = ParticleEffects.CreateRain();
                rain.Position = centerPosition + new Vector3(0, 30, 0);
                weatherEmitter = particleSystem.AddEmitter(rain);
                break;
                
            case WeatherType.Snow:
                var snow = ParticleEffects.CreateSnow();
                snow.Position = centerPosition + new Vector3(0, 30, 0);
                weatherEmitter = particleSystem.AddEmitter(snow);
                
                // Add gentle wind
                var wind = new WindModifier(new Vector3(0.5f, 0, 0.3f), 0.5f, 0.1f);
                particleSystem.AddModifier(wind);
                break;
        }
    }
    
    public void Update(Vector3 cameraPosition)
    {
        // Keep weather centered on camera
        if (weatherEmitter != null)
        {
            weatherEmitter.Position = cameraPosition + new Vector3(0, 30, 0);
        }
    }
}
```

---

## Troubleshooting

### Particles Not Visible

- Check blend state: `particleSystem.BlendState = BlendState.Additive;`
- Verify camera view/projection matrices
- Check particle colors have alpha > 0
- Ensure emitter is active: `emitter.Play();`

### Performance Issues

- Reduce `MaxParticles`
- Lower `EmissionRate`
- Shorten particle lifetimes
- Remove unnecessary modifiers
- Cull distant particle systems

### Particles Not Moving

- Check gravity is set: `settings.Gravity = new Vector3(0, -9.8f, 0);`
- Verify velocity ranges are non-zero
- Ensure Update() is being called with deltaTime

---

For more information, see the [API Reference](API_REFERENCE.md) and [Framework Summary](FRAMEWORK_SUMMARY.md).
