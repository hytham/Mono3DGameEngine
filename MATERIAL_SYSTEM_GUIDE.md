# Material & Shader System - Complete Guide

## 🎨 Overview

The Material & Shader System adds professional-grade visual customization to your 3D games with an easy-to-learn approach perfect for beginners and experts alike!

## 📚 Documentation Files

1. **[SIMPLESL_TUTORIAL.md](SIMPLESL_TUTORIAL.md)** - Learn SimpleSL in 10 minutes!
2. **[MATERIAL_EXAMPLES.md](MATERIAL_EXAMPLES.md)** - Comprehensive examples and recipes
3. **This Guide** - System overview and quick reference

---

## 🚀 Quick Start

### 1. Using Material Presets (Easiest)

```csharp
// Apply ready-made materials
var cube = new GameObject("Cube");
var renderer = cube.AddComponent<PrimitiveRenderer>();
renderer.Material = MaterialPresets.CreateMetal();

// Available presets:
MaterialPresets.CreateDefault()
MaterialPresets.CreateMetal()
MaterialPresets.CreatePlastic()
MaterialPresets.CreateWood()
MaterialPresets.CreateGlass()
MaterialPresets.CreateSkin()
MaterialPresets.CreateFabric()
MaterialPresets.CreateEmissive(color, intensity)
```

### 2. Using SimpleSL (Easy & Fun!)

```csharp
string materialCode = @"
material ""GlowingSphere"" {
    color: rgb(100, 200, 255)
    metallic: 0.0
    roughness: 0.2
    emission: rgb(100, 200, 255) * 1.5
}
";

Material mat = SimpleSL.ParseMaterial(materialCode);
renderer.Material = mat;
```

### 3. Using Material Builder (Programmatic)

```csharp
Material mat = new MaterialBuilder("Custom")
    .Color(200, 100, 50)
    .Metallic(0.8f)
    .Roughness(0.3f)
    .Emission(Color.Orange, 0.5f)
    .Build();
```

---

## 🎮 Game Object System

### Characters

```csharp
using Mono3DGameEngine.GameObjects;

// Create character
Character hero = CharacterFactory.CreatePlayer("Hero");

// Set materials for body parts
hero.SetBodyPartMaterial("Skin", MaterialPresets.CreateSkin());
hero.SetBodyPartMaterial("Armor", MaterialPresets.CreateMetal());

// Character stats
hero.Health = 100f;
hero.Speed = 5.0f;
hero.TakeDamage(20f);
hero.Heal(10f);
```

### Props

```csharp
// Create interactive props
Prop sword = PropFactory.CreateWeapon("Sword");
Prop chest = PropFactory.CreateContainer("Treasure");
Prop coin = PropFactory.CreateCollectible("Gold");

// Equip to character
hero.Equip("RightHand", sword);

// Custom props
var statue = new GameObject("Statue");
var prop = statue.AddComponent<Prop>();
prop.Material = MaterialPresets.CreateWood();
prop.IsInteractable = true;
```

---

## 📖 SimpleSL Language Reference

### Basic Syntax

```
material "MaterialName" {
    color: rgb(r, g, b)
    metallic: 0.0-1.0
    roughness: 0.0-1.0
    specular: 0.0-1.0
    emission: rgb(r, g, b) * intensity
    transparent: true/false
    doubleSided: true/false
}
```

### Property Guide

| Property | Range | Description | Example |
|----------|-------|-------------|---------|
| `color` | rgb(0-255, 0-255, 0-255) | Base color | `rgb(255, 0, 0)` |
| `metallic` | 0.0 - 1.0 | Metal-ness | `0.9` = metal, `0.0` = non-metal |
| `roughness` | 0.0 - 1.0 | Surface roughness | `0.0` = mirror, `1.0` = matte |
| `specular` | 0.0 - 1.0 | Highlight strength | `0.8` = shiny |
| `emission` | color * intensity | Glow effect | `rgb(255, 0, 0) * 2.0` |
| `transparent` | true/false | Enable transparency | `true` for glass |
| `doubleSided` | true/false | Render both sides | `true` for leaves |

---

## 🎨 Material Recipes

### Metals

```
// Chrome
color: rgb(220, 220, 220), metallic: 1.0, roughness: 0.05

// Gold
color: rgb(255, 215, 0), metallic: 1.0, roughness: 0.2

// Rusty Iron
color: rgb(140, 70, 40), metallic: 0.5, roughness: 0.8
```

### Organics

```
// Wood
color: rgb(139, 90, 43), metallic: 0.0, roughness: 0.8

// Stone
color: rgb(100, 100, 90), metallic: 0.0, roughness: 0.95

// Skin
color: rgb(255, 220, 177), metallic: 0.0, roughness: 0.6
```

### Special Effects

```
// Glass
color: rgba(255, 255, 255, 100), roughness: 0.05, transparent: true

// Glowing Crystal
color: rgb(150, 200, 255), emission: rgb(150, 200, 255) * 2.0

// Lava
color: rgb(255, 100, 0), emission: rgb(255, 100, 0) * 3.0
```

---

## 💡 Material Properties Explained

### Metallic
- **0.0**: Non-metallic (wood, plastic, stone, skin)
- **0.5**: Semi-metallic
- **1.0**: Full metal (chrome, gold, steel)

### Roughness
- **0.0**: Mirror-smooth, perfect reflections
- **0.5**: Semi-glossy
- **1.0**: Completely matte, no reflections

### Specular
- **0.0**: No highlights
- **0.5**: Normal highlights
- **1.0**: Very bright, glossy highlights

### Emission
- Multiplier determines glow intensity
- `* 0.5` = subtle glow
- `* 1.0` = normal glow
- `* 2.0+` = intense glow

---

## 🔧 Advanced Usage

### Dynamic Material Changes

```csharp
public class AnimatedMaterial : Component
{
    private Material _material;
    
    public override void Update(GameTime gameTime)
    {
        // Pulse emission
        float pulse = (MathF.Sin(Time.TotalTime * 2f) + 1f) / 2f;
        _material.Emission = pulse * 2f;
    }
}
```

### Material Swapping

```csharp
Material normal = MaterialPresets.CreateDefault();
Material damaged = MaterialPresets.CreateMetal();

public void OnDamaged()
{
    var renderer = GetComponent<PrimitiveRenderer>();
    renderer.Material = damaged;
}
```

### Custom Material Parameters

```csharp
Material mat = new Material("Custom");
mat.SetParameter("CustomValue", 1.5f);
mat.SetParameter("CustomColor", Color.Red);

float value = mat.GetParameter<float>("CustomValue");
```

---

## 📊 System Architecture

```
Material
├── Base Properties (color, alpha)
├── PBR Properties (metallic, roughness, specular)
├── Emission (color, intensity)
├── Textures (diffuse, normal, specular, emissive)
├── Flags (transparent, double-sided)
└── Custom Parameters

SimpleSL Parser
├── Material Definition Parser
├── Property Extraction
├── Color Parsing (RGB/RGBA)
└── Material Generation

Character System
├── Character Component
├── Body Part Materials
├── Equipment System
└── Stats (health, speed)

Prop System
├── Prop Component
├── Prop Types (weapon, container, etc.)
├── Interaction System
└── Material Integration
```

---

## 🎯 Use Cases

### Game Characters
- Different materials for skin, armor, clothing
- Dynamic material changes (damage, power-ups)
- Equipment with custom materials

### Environment Props
- Interactive objects with distinct materials
- Collectibles with glowing effects
- Decorative objects with realistic materials

### Visual Effects
- Glowing power-ups
- Magic effects
- Energy shields
- Particle systems

---

## ✅ Best Practices

1. **Start with Presets**: Use `MaterialPresets` for common materials
2. **Use SimpleSL for Custom**: Write custom materials in SimpleSL for readability
3. **Cache Materials**: Reuse materials instead of creating duplicates
4. **Test Values**: Experiment with property values to find the perfect look
5. **Combine Systems**: Use materials with characters, props, and physics

---

## 🎓 Learning Path

1. **Beginner**: Start with `MaterialPresets`
2. **Intermediate**: Learn SimpleSL from `SIMPLESL_TUTORIAL.md`
3. **Advanced**: Use `MaterialBuilder` for dynamic materials
4. **Expert**: Create custom shaders and integrate with the system

---

## 📝 Quick Reference

### Code Templates

**Apply Preset:**
```csharp
renderer.Material = MaterialPresets.CreateMetal();
```

**SimpleSL:**
```csharp
string mat = @"material ""Name"" { color: rgb(255,0,0) }";
renderer.Material = SimpleSL.ParseMaterial(mat);
```

**Builder:**
```csharp
renderer.Material = new MaterialBuilder("Name")
    .Color(255, 0, 0).Metallic(0.9f).Build();
```

**Character:**
```csharp
Character c = CharacterFactory.CreatePlayer("Hero");
c.SetBodyPartMaterial("Armor", MaterialPresets.CreateMetal());
```

**Prop:**
```csharp
Prop p = PropFactory.CreateWeapon("Sword");
p.Material = MaterialPresets.CreateMetal();
```

---

## 🎮 Complete Example

```csharp
public class MaterialDemoScene : Scene
{
    public override void Initialize()
    {
        // Camera
        var camera = new GameObject("Camera");
        camera.Transform.Position = new Vector3(0, 5, 15);
        camera.AddComponent<Camera>();
        camera.AddComponent<FirstPersonCamera>();
        AddGameObject(camera);
        
        // Metal sphere
        CreateSphere("Metal", MaterialPresets.CreateMetal(), 
            new Vector3(-3, 1, 0));
        
        // Glowing crystal
        string crystalMat = @"
            material ""Crystal"" {
                color: rgb(150, 200, 255)
                roughness: 0.1
                emission: rgb(150, 200, 255) * 2.0
            }
        ";
        CreateSphere("Crystal", SimpleSL.ParseMaterial(crystalMat), 
            new Vector3(0, 1, 0));
        
        // Custom material
        Material custom = new MaterialBuilder("Custom")
            .Color(255, 100, 50)
            .Metallic(0.7f)
            .Roughness(0.3f)
            .Build();
        CreateSphere("Custom", custom, new Vector3(3, 1, 0));
        
        // Character with materials
        Character hero = CharacterFactory.CreatePlayer("Hero");
        hero.GameObject.Transform.Position = new Vector3(0, 1, 5);
        hero.SetBodyPartMaterial("Armor", MaterialPresets.CreateMetal());
        AddGameObject(hero.GameObject);
        
        base.Initialize();
    }
    
    void CreateSphere(string name, Material mat, Vector3 pos)
    {
        var obj = new GameObject(name);
        obj.Transform.Position = pos;
        var renderer = obj.AddComponent<PrimitiveRenderer>();
        renderer.Type = PrimitiveRenderer.PrimitiveType.Sphere;
        renderer.Material = mat;
        AddGameObject(obj);
    }
}
```

---

**Now you have a complete material and shader system! 🎨✨**

See the tutorial and examples files for more details!
