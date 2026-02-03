# SimpleSL Tutorial - Simple Shading Language

## What is SimpleSL?

SimpleSL (Simple Shading Language) is an **easy-to-learn** material description language designed for game developers who want to create beautiful materials without learning complex shader programming.

**Why SimpleSL?**
- ✅ **No programming knowledge required**
- ✅ **Human-readable syntax**
- ✅ **Instant results**
- ✅ **Perfect for artists and beginners**
- ✅ **Can be learned in 10 minutes**

---

## Your First Material (2 minutes)

### Step 1: The Basic Structure

Every SimpleSL material starts like this:

```
material "MyMaterialName" {
    // Your properties go here
}
```

### Step 2: Add a Color

```
material "RedMaterial" {
    color: rgb(255, 0, 0)
}
```

That's it! You just created a red material.

### Step 3: Use It in Code

```csharp
string redMaterial = @"
material ""RedMaterial"" {
    color: rgb(255, 0, 0)
}
";

Material mat = SimpleSL.ParseMaterial(redMaterial);

// Apply to a cube
var cube = new GameObject("Cube");
var renderer = cube.AddComponent<PrimitiveRenderer>();
renderer.Material = mat;
```

---

## Understanding Colors

### RGB Colors

Colors use `rgb(red, green, blue)` where each value is 0-255:

```
color: rgb(255, 0, 0)      // Pure red
color: rgb(0, 255, 0)      // Pure green
color: rgb(0, 0, 255)      // Pure blue
color: rgb(255, 255, 0)    // Yellow (red + green)
color: rgb(255, 128, 0)    // Orange
color: rgb(128, 128, 128)  // Gray
```

### RGBA Colors (with transparency)

Add an alpha channel (0-255) for transparency:

```
color: rgba(255, 0, 0, 255)    // Fully opaque red
color: rgba(255, 0, 0, 128)    // Half-transparent red
color: rgba(255, 0, 0, 0)      // Fully transparent
```

**Tip:** 0 = fully transparent, 255 = fully opaque

---

## Material Properties (The Fun Part!)

### Metallic - Is it metal?

`metallic: 0.0` to `1.0`

```
metallic: 0.0    // Not metal (plastic, wood, stone)
metallic: 0.5    // Semi-metallic
metallic: 1.0    // Full metal (chrome, gold, steel)
```

**Example:**
```
material "Chrome" {
    color: rgb(220, 220, 220)
    metallic: 1.0
}
```

### Roughness - How shiny?

`roughness: 0.0` to `1.0`

```
roughness: 0.0    // Mirror-smooth, super shiny
roughness: 0.5    // Semi-shiny
roughness: 1.0    // Completely matte, no shine
```

**Example:**
```
material "Polished Metal" {
    color: rgb(200, 200, 200)
    metallic: 1.0
    roughness: 0.1    // Very shiny!
}
```

### Specular - Highlight brightness

`specular: 0.0` to `1.0`

```
specular: 0.0    // No highlights
specular: 0.5    // Normal highlights
specular: 1.0    // Very bright highlights
```

---

## Making Things Glow! ✨

### Emission - The Glow Effect

```
emission: rgb(r, g, b) * intensity
```

**Examples:**
```
// Soft blue glow
emission: rgb(100, 200, 255) * 0.5

// Bright red glow
emission: rgb(255, 0, 0) * 2.0

// Intense white glow
emission: rgb(255, 255, 255) * 5.0
```

**Complete Glowing Material:**
```
material "MagicCrystal" {
    color: rgb(150, 200, 255)
    metallic: 0.0
    roughness: 0.1
    emission: rgb(150, 200, 255) * 1.5
}
```

---

## Material Type Examples

### 🔩 Metal Materials

**Chrome:**
```
material "Chrome" {
    color: rgb(220, 220, 220)
    metallic: 1.0
    roughness: 0.05
    specular: 0.95
}
```

**Gold:**
```
material "Gold" {
    color: rgb(255, 215, 0)
    metallic: 1.0
    roughness: 0.2
    specular: 0.9
}
```

**Rusty Iron:**
```
material "Rust" {
    color: rgb(140, 70, 40)
    metallic: 0.5
    roughness: 0.8
}
```

### 🪵 Organic Materials

**Wood:**
```
material "Oak" {
    color: rgb(139, 90, 43)
    metallic: 0.0
    roughness: 0.8
    specular: 0.1
}
```

**Stone:**
```
material "Granite" {
    color: rgb(100, 100, 90)
    metallic: 0.0
    roughness: 0.95
    specular: 0.1
}
```

**Skin:**
```
material "Skin" {
    color: rgb(255, 220, 177)
    metallic: 0.0
    roughness: 0.6
    specular: 0.3
}
```

### 💎 Special Materials

**Glass:**
```
material "Glass" {
    color: rgba(255, 255, 255, 100)
    metallic: 0.0
    roughness: 0.05
    specular: 0.95
    transparent: true
}
```

**Glowing Lava:**
```
material "Lava" {
    color: rgb(255, 100, 0)
    metallic: 0.0
    roughness: 0.7
    emission: rgb(255, 100, 0) * 3.0
}
```

**Magic Energy:**
```
material "MagicEnergy" {
    color: rgb(150, 0, 255)
    metallic: 0.0
    roughness: 0.1
    emission: rgb(150, 0, 255) * 5.0
    transparent: true
}
```

---

## Advanced Features

### Double-Sided Rendering

Show both sides of a surface (useful for thin objects like leaves):

```
material "Leaf" {
    color: rgb(50, 200, 50)
    roughness: 0.8
    doubleSided: true
}
```

### Transparency

Enable transparency for see-through materials:

```
material "Window" {
    color: rgba(200, 220, 255, 150)
    roughness: 0.05
    specular: 0.9
    transparent: true
}
```

---

## Common Material Recipes

### 🎮 Game Object Materials

**Player Armor:**
```
material "HeroArmor" {
    color: rgb(150, 150, 180)
    metallic: 0.85
    roughness: 0.3
    emission: rgb(100, 100, 255) * 0.2
}
```

**Enemy Eye Glow:**
```
material "EnemyEyes" {
    color: rgb(255, 0, 0)
    emission: rgb(255, 0, 0) * 4.0
}
```

**Treasure Chest:**
```
material "Chest" {
    color: rgb(120, 80, 40)
    metallic: 0.0
    roughness: 0.7
}
```

**Health Potion:**
```
material "HealthPotion" {
    color: rgba(255, 50, 50, 200)
    roughness: 0.1
    emission: rgb(255, 50, 50) * 1.0
    transparent: true
}
```

---

## Tips & Tricks

### 💡 Best Practices

1. **Start Simple:** Begin with just color, then add properties
2. **Use Presets:** Start with presets and modify them
3. **Test Values:** Try different values to see what looks best
4. **Reference Reality:** Look at real-world materials for inspiration

### 🎨 Material Combos That Work

**Shiny Metal:**
- Metallic: 0.9-1.0
- Roughness: 0.1-0.3
- Specular: 0.8-0.95

**Matte Plastic:**
- Metallic: 0.0
- Roughness: 0.6-0.8
- Specular: 0.3-0.5

**Glowing Object:**
- Emission: Use same color as base * 1-5
- Roughness: 0.1-0.3 for magical, 0.7-1.0 for natural

**Glass/Crystal:**
- Roughness: 0.0-0.1
- Specular: 0.9-0.95
- Transparent: true
- Alpha: 0.2-0.5

---

## Quick Reference Card

```
material "Name" {
    // COLOR (Required)
    color: rgb(0-255, 0-255, 0-255)
    color: rgba(0-255, 0-255, 0-255, 0-255)
    
    // PROPERTIES (Optional, 0.0-1.0)
    metallic: 0.0-1.0      // 0=non-metal, 1=metal
    roughness: 0.0-1.0     // 0=shiny, 1=matte
    specular: 0.0-1.0      // Highlight strength
    
    // GLOW (Optional)
    emission: rgb(r, g, b) * intensity
    
    // FLAGS (Optional)
    transparent: true      // Enable transparency
    doubleSided: true      // Show both sides
}
```

---

## Practice Exercises

### Exercise 1: Create These Materials

Try creating these materials yourself:

1. **Copper** - Orange-brown metal
2. **Rubber** - Black, matte, no shine
3. **Diamond** - Clear, super shiny
4. **Burning Coal** - Black with red glow
5. **Ice** - Blue-tinted transparent

<details>
<summary>Click to see solutions</summary>

```
// 1. Copper
material "Copper" {
    color: rgb(184, 115, 51)
    metallic: 1.0
    roughness: 0.4
}

// 2. Rubber
material "Rubber" {
    color: rgb(40, 40, 40)
    metallic: 0.0
    roughness: 1.0
    specular: 0.0
}

// 3. Diamond
material "Diamond" {
    color: rgba(255, 255, 255, 100)
    metallic: 0.0
    roughness: 0.0
    specular: 1.0
    transparent: true
}

// 4. Burning Coal
material "BurningCoal" {
    color: rgb(40, 40, 40)
    metallic: 0.0
    roughness: 0.9
    emission: rgb(255, 50, 0) * 2.0
}

// 5. Ice
material "Ice" {
    color: rgba(200, 220, 255, 150)
    metallic: 0.0
    roughness: 0.1
    specular: 0.9
    transparent: true
}
```
</details>

---

## Next Steps

Now that you know SimpleSL, you can:

1. **Create materials** for all your game objects
2. **Experiment** with different property combinations
3. **Build a library** of reusable materials
4. **Share** your materials with your team

**Remember:** There are no wrong answers in material creation - if it looks good, it IS good! 🎨

---

## Getting Help

- Check **MATERIAL_EXAMPLES.md** for more examples
- See **API_REFERENCE.md** for programmatic API
- Experiment and have fun!

**Happy Material Creating! 🎮✨**
