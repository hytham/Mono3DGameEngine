# Material and Shader System Examples

## Table of Contents
- [Basic Material Usage](#basic-material-usage)
- [SimpleSL Shading Language](#simplesl-shading-language)
- [Material Builder API](#material-builder-api)
- [Character Materials](#character-materials)
- [Prop Materials](#prop-materials)
- [Advanced Examples](#advanced-examples)

---

## Basic Material Usage

### Creating Materials from Presets

```csharp
using Mono3DGameEngine.Graphics;

// Use predefined material presets
Material metal = MaterialPresets.CreateMetal();
Material plastic = MaterialPresets.CreatePlastic();
Material wood = MaterialPresets.CreateWood();
Material glass = MaterialPresets.CreateGlass();
Material skin = MaterialPresets.CreateSkin();
Material fabric = MaterialPresets.CreateFabric();

// Create glowing material
Material glow = MaterialPresets.CreateEmissive(Color.Cyan, 1.5f);
```

### Applying Materials to Objects

```csharp
// Apply to primitive renderer
var cube = new GameObject("Cube");
var renderer = cube.AddComponent<PrimitiveRenderer>();
renderer.Type = PrimitiveRenderer.PrimitiveType.Cube;
renderer.Material = MaterialPresets.CreateMetal();

// Apply to mesh renderer
var characterObj = new GameObject("Character");
var meshRenderer = characterObj.AddComponent<MeshRenderer>();
meshRenderer.Model = myCharacterModel;
meshRenderer.Material = MaterialPresets.CreateSkin();
```

### Customizing Materials

```csharp
Material customMaterial = new Material("My Material");
customMaterial.DiffuseColor = new Color(200, 100, 50);
customMaterial.Metallic = 0.8f;
customMaterial.Roughness = 0.3f;
customMaterial.Specular = 0.9f;
customMaterial.SpecularPower = 128f;

// Add emission
customMaterial.EmissiveColor = Color.Orange;
customMaterial.Emission = 0.5f;

// Enable transparency
customMaterial.Alpha = 0.7f;
customMaterial.IsTransparent = true;
```

---

## SimpleSL Shading Language

### SimpleSL Syntax

SimpleSL is an easy-to-learn shading language designed for beginners!

**Basic Structure:**
```
material "MaterialName" {
    // Properties go here
    property: value
}
```

### Complete SimpleSL Example

```csharp
string sslCode = @"
material ""GlowingMetal"" {
    // Base color
    color: rgb(200, 200, 200)
    
    // Material properties (0.0 to 1.0)
    metallic: 0.9
    roughness: 0.2
    specular: 0.95
    
    // Emission (glowing)
    emission: rgb(255, 100, 0) * 0.5
    
    // Advanced options
    doubleSided: true
    transparent: false
}
";

Material material = SimpleSL.ParseMaterial(sslCode);
```

### SimpleSL Properties Reference

```
// Colors
color: rgb(255, 128, 0)              // Red, Green, Blue (0-255)
color: rgba(255, 128, 0, 200)        // With alpha channel

// Material Properties (0.0 to 1.0)
metallic: 0.9       // 0 = non-metal, 1 = full metal
roughness: 0.3      // 0 = smooth/shiny, 1 = rough/matte
specular: 0.8       // Specular reflection strength

// Emission (Glow)
emission: rgb(255, 0, 0) * 1.5       // Color * intensity

// Flags
doubleSided: true   // Render both sides
transparent: true   // Enable transparency
```

### SimpleSL Material Examples

**Shiny Metal:**
```csharp
string metal = @"
material ""Chrome"" {
    color: rgb(220, 220, 220)
    metallic: 1.0
    roughness: 0.1
    specular: 0.95
}
";
```

**Glowing Crystal:**
```csharp
string crystal = @"
material ""MagicCrystal"" {
    color: rgba(100, 200, 255, 200)
    metallic: 0.0
    roughness: 0.05
    specular: 0.9
    emission: rgb(100, 200, 255) * 2.0
    transparent: true
}
";
```

**Rough Stone:**
```csharp
string stone = @"
material ""Rock"" {
    color: rgb(100, 100, 90)
    metallic: 0.0
    roughness: 0.95
    specular: 0.1
}
";
```

**Wood:**
```csharp
string wood = @"
material ""Oak"" {
    color: rgb(139, 90, 43)
    metallic: 0.0
    roughness: 0.8
    specular: 0.1
}
";
```

---

## Material Builder API

For programmatic material creation, use the fluent MaterialBuilder API:

```csharp
using Mono3DGameEngine.Graphics;

// Create a glowing blue metal
Material material = new MaterialBuilder("Electric Metal")
    .Color(50, 100, 200)           // RGB color
    .Metallic(0.9f)                // Metallic property
    .Roughness(0.2f)               // Surface roughness
    .Specular(0.95f, 128f)        // Specular + power
    .Emission(Color.Cyan, 1.0f)   // Emission color + intensity
    .Build();

// With textures
Material textured = new MaterialBuilder("Textured")
    .Color(Color.White)
    .Texture(myDiffuseTexture)
    .NormalMap(myNormalMap)
    .SpecularMap(mySpecMap)
    .TextureScale(2f, 2f)
    .Build();

// Transparent material
Material glass = new MaterialBuilder("Glass")
    .Color(255, 255, 255)
    .Alpha(0.3f)
    .Transparent(true)
    .Specular(0.95f)
    .Build();
```

---

## Character Materials

### Creating a Complete Character

```csharp
using Mono3DGameEngine.GameObjects;

// Create character
Character player = CharacterFactory.CreatePlayer("Hero");

// Set materials for different body parts
player.SetBodyPartMaterial("Skin", MaterialPresets.CreateSkin());
player.SetBodyPartMaterial("Hair", new MaterialBuilder("Hair")
    .Color(50, 30, 20)
    .Roughness(0.7f)
    .Build());

player.SetBodyPartMaterial("Armor", new MaterialBuilder("Plate Armor")
    .Color(150, 150, 150)
    .Metallic(0.9f)
    .Roughness(0.3f)
    .Build());

player.SetBodyPartMaterial("Cape", new MaterialBuilder("Red Cape")
    .Color(180, 20, 20)
    .Roughness(0.8f)
    .Build());
```

### Character with SimpleSL

```csharp
// Define character skin material
string skinMaterial = @"
material ""CharacterSkin"" {
    color: rgb(255, 220, 177)
    metallic: 0.0
    roughness: 0.6
    specular: 0.3
}
";

// Define armor material
string armorMaterial = @"
material ""IronArmor"" {
    color: rgb(120, 120, 120)
    metallic: 0.85
    roughness: 0.4
    specular: 0.9
}
";

Character warrior = CharacterFactory.CreatePlayer("Warrior");
warrior.SetBodyPartMaterial("Skin", SimpleSL.ParseMaterial(skinMaterial));
warrior.SetBodyPartMaterial("Armor", SimpleSL.ParseMaterial(armorMaterial));
```

### Character Equipment

```csharp
// Create a weapon
Prop sword = PropFactory.CreateWeapon("Legendary Sword");
sword.Material = new MaterialBuilder("Enchanted Steel")
    .Color(200, 200, 255)
    .Metallic(1.0f)
    .Roughness(0.15f)
    .Emission(Color.Blue, 0.3f)  // Magical glow
    .Build();

// Equip to character
player.Equip("RightHand", sword);
```

---

## Prop Materials

### Creating Props with Materials

```csharp
using Mono3DGameEngine.GameObjects;

// Treasure chest
Prop chest = PropFactory.CreateContainer("Treasure Chest");
chest.Material = MaterialPresets.CreateWood();

// Glowing collectible coin
Prop coin = PropFactory.CreateCollectible("Gold Coin", Color.Gold);
// Material is auto-created as emissive

// Custom prop
Prop statue = PropFactory.CreateDecoration("Ancient Statue");
statue.Material = new MaterialBuilder("Weathered Stone")
    .Color(80, 80, 70)
    .Roughness(0.95f)
    .Build();
```

### Interactive Props

```csharp
// Create a glowing button
var buttonObj = new GameObject("MagicButton");
var button = buttonObj.AddComponent<Prop>();
button.PropName = "Activation Button";
button.Type = PropType.Button;
button.IsInteractable = true;
button.InteractionRange = 3.0f;

// Glowing material using SimpleSL
string buttonMaterial = @"
material ""GlowButton"" {
    color: rgb(100, 255, 100)
    metallic: 0.0
    roughness: 0.2
    emission: rgb(100, 255, 100) * 2.0
}
";
button.Material = SimpleSL.ParseMaterial(buttonMaterial);
```

---

## Advanced Examples

### Dynamic Material Modification

```csharp
// Animate material properties
public class PulsingMaterial : Component
{
    private Material _material;
    private float _time;
    
    public override void Initialize()
    {
        var renderer = GameObject.GetComponent<PrimitiveRenderer>();
        _material = renderer?.Material;
    }
    
    public override void Update(GameTime gameTime)
    {
        if (_material != null)
        {
            _time += Time.DeltaTime;
            
            // Pulse emission
            float pulse = (MathF.Sin(_time * 3f) + 1f) / 2f;
            _material.Emission = pulse * 2f;
        }
    }
}
```

### Material Swapping

```csharp
// Switch between materials
Material normalMaterial = MaterialPresets.CreatePlastic();
Material damagedMaterial = new MaterialBuilder("Damaged")
    .Color(150, 50, 50)
    .Roughness(0.9f)
    .Build();

public void TakeDamage()
{
    var renderer = GetComponent<PrimitiveRenderer>();
    if (renderer != null)
    {
        renderer.Material = damagedMaterial;
    }
}
```

### Complete Scene Example

```csharp
public class MaterialShowcaseScene : Scene
{
    public override void Initialize()
    {
        // Camera
        var camera = new GameObject("Camera");
        camera.Transform.Position = new Vector3(0, 5, 15);
        camera.AddComponent<Camera>();
        camera.AddComponent<FirstPersonCamera>();
        AddGameObject(camera);
        
        // Create various material examples
        CreateMaterialSample("Metal", MaterialPresets.CreateMetal(), new Vector3(-5, 1, 0));
        CreateMaterialSample("Glass", MaterialPresets.CreateGlass(), new Vector3(-2.5f, 1, 0));
        CreateMaterialSample("Wood", MaterialPresets.CreateWood(), new Vector3(0, 1, 0));
        CreateMaterialSample("Plastic", MaterialPresets.CreatePlastic(), new Vector3(2.5f, 1, 0));
        
        // Glowing sphere
        var glow = new GameObject("GlowingSphere");
        glow.Transform.Position = new Vector3(5, 1, 0);
        var glowRenderer = glow.AddComponent<PrimitiveRenderer>();
        glowRenderer.Type = PrimitiveRenderer.PrimitiveType.Sphere;
        glowRenderer.Material = MaterialPresets.CreateEmissive(Color.Cyan, 2.0f);
        AddGameObject(glow);
        
        // Ground
        var ground = new GameObject("Ground");
        ground.Transform.Scale = new Vector3(50, 1, 50);
        var groundRenderer = ground.AddComponent<PrimitiveRenderer>();
        groundRenderer.Type = PrimitiveRenderer.PrimitiveType.Plane;
        groundRenderer.Material = new MaterialBuilder("Ground")
            .Color(50, 70, 50)
            .Roughness(0.9f)
            .Build();
        AddGameObject(ground);
        
        base.Initialize();
    }
    
    private void CreateMaterialSample(string name, Material material, Vector3 position)
    {
        var obj = new GameObject(name);
        obj.Transform.Position = position;
        var renderer = obj.AddComponent<PrimitiveRenderer>();
        renderer.Type = PrimitiveRenderer.PrimitiveType.Sphere;
        renderer.Material = material;
        AddGameObject(obj);
    }
}
```

### Character with Full Setup

```csharp
public class HeroCharacter : Component
{
    private Character _character;
    
    public override void Initialize()
    {
        _character = GameObject.AddComponent<Character>();
        _character.CharacterName = "Hero";
        _character.Type = CharacterType.Player;
        
        // Setup materials
        SetupCharacterMaterials();
        
        // Equip items
        EquipStartingGear();
    }
    
    private void SetupCharacterMaterials()
    {
        // Skin
        _character.SetBodyPartMaterial("Skin", SimpleSL.ParseMaterial(@"
            material ""Skin"" {
                color: rgb(255, 220, 177)
                roughness: 0.6
                specular: 0.3
            }
        "));
        
        // Armor
        _character.SetBodyPartMaterial("Armor", SimpleSL.ParseMaterial(@"
            material ""Enchanted Armor"" {
                color: rgb(150, 150, 200)
                metallic: 0.9
                roughness: 0.25
                emission: rgb(100, 100, 255) * 0.2
            }
        "));
    }
    
    private void EquipStartingGear()
    {
        // Create and equip sword
        var sword = PropFactory.CreateWeapon("Hero's Sword");
        sword.Material = MaterialPresets.CreateMetal();
        _character.Equip("RightHand", sword);
    }
}
```

---

## Quick Reference

### Material Properties
- `DiffuseColor` - Base color (Color)
- `Metallic` - 0.0 (non-metal) to 1.0 (full metal)
- `Roughness` - 0.0 (smooth) to 1.0 (rough)
- `Specular` - Specular reflection strength
- `SpecularPower` - Specular highlight size
- `Emission` - Emission intensity
- `EmissiveColor` - Emission color
- `Alpha` - Transparency (0.0 to 1.0)

### SimpleSL Quick Syntax
```
material "Name" {
    color: rgb(r, g, b)
    metallic: 0.0-1.0
    roughness: 0.0-1.0
    specular: 0.0-1.0
    emission: rgb(r, g, b) * intensity
    transparent: true/false
    doubleSided: true/false
}
```

### Material Presets
- `MaterialPresets.CreateDefault()`
- `MaterialPresets.CreateMetal()`
- `MaterialPresets.CreatePlastic()`
- `MaterialPresets.CreateWood()`
- `MaterialPresets.CreateGlass()`
- `MaterialPresets.CreateSkin()`
- `MaterialPresets.CreateFabric()`
- `MaterialPresets.CreateEmissive(color, intensity)`
