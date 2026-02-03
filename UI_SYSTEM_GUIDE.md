# UI System Plugin - Complete Guide

## Overview

The UI System Plugin provides a powerful HTML/CSS-based interface creation system for the Mono3D Game Engine. Build beautiful in-game and out-of-game UIs using familiar web technologies!

## Features

✅ **HTML-Based Structure** - Use HTML tags to define UI layout  
✅ **CSS Styling** - Style elements with CSS properties  
✅ **Event Binding** - Bind click and interaction events to game logic  
✅ **Multiple Documents** - Manage multiple UI screens  
✅ **Layout Engine** - Automatic positioning and sizing  
✅ **Interactive Elements** - Buttons, inputs, panels, labels  
✅ **Hover States** - Visual feedback on mouse hover  
✅ **Text Input** - Keyboard input support  
✅ **Responsive** - Percentage-based sizing  

## Quick Start

```csharp
using Mono3DGameEngine.Plugins;
using Mono3DGameEngine.Plugins.Examples;

// Load the plugin
pluginManager.LoadPlugin(typeof(UISystemPlugin));
pluginManager.InitializePlugins();

// Get the UI system service
var uiPlugin = pluginManager.GetPlugin("ui-system");
var ui = uiPlugin.Instance as UISystemPlugin;

// Load a font (required for text rendering)
ui.LoadFont("default", Content.Load<SpriteFont>("Fonts/Arial"));
```

## Creating UI with HTML

### Basic Structure

```csharp
string html = @"
<div id='mainMenu'>
    <label>Main Menu</label>
    <button id='playButton' onclick='startGame'>Play Game</button>
    <button id='optionsButton' onclick='showOptions'>Options</button>
    <button id='quitButton' onclick='quit'>Quit</button>
</div>
";

ui.LoadUI("mainMenu", html);
```

### Supported HTML Tags

- **`<div>`** - Container/panel
- **`<label>`** - Text label
- **`<button>`** - Clickable button
- **`<input>`** - Text input field
- **`<img>`** - Image (with src attribute)
- **`<span>`** - Inline text

### HTML Attributes

```html
<!-- ID for querying -->
<div id="myPanel"></div>

<!-- Class for CSS styling -->
<button class="primaryButton">Click Me</button>

<!-- Event handlers -->
<button onclick="handleClick">Submit</button>
<div onmouseover="handleHover" onmouseout="handleLeave"></div>

<!-- Inline styles -->
<div style="width: 200px; height: 100px; background-color: blue;"></div>
```

## Styling with CSS

### Basic CSS

```csharp
string css = @"
button {
    width: 200px;
    height: 50px;
    background-color: #4CAF50;
    color: white;
    border: 2px solid #45a049;
    padding: 10px;
    margin: 5px;
}

button:hover {
    background-color: #45a049;
}

.primaryButton {
    background-color: blue;
}

#playButton {
    width: 250px;
}
";

ui.LoadUI("mainMenu", html, css);
```

### Supported CSS Properties

#### Layout & Sizing
```css
width: 200px;           /* Fixed width in pixels */
width: 50%;             /* Percentage of parent */
height: 100px;
position: absolute;     /* absolute or relative */
left: 10px;
top: 20px;
right: 10px;
bottom: 20px;
```

#### Colors
```css
background-color: red;      /* Named colors */
background-color: #FF0000;  /* Hex colors */
background-color: rgb(255, 0, 0);  /* RGB */
color: white;              /* Text color */
```

#### Spacing
```css
padding: 10px;             /* All sides */
padding: 10px 20px;        /* Vertical Horizontal */
padding: 10px 20px 30px 40px;  /* Top Right Bottom Left */
margin: 5px;
```

#### Borders
```css
border: 2px solid black;
border-radius: 5px;
```

#### Display & Appearance
```css
display: none;             /* Hide element */
opacity: 0.5;             /* Transparency (0-1) */
text-align: center;       /* left, center, right */
font-size: 20px;
```

### CSS Selectors

```css
/* Tag selector */
button { background-color: green; }

/* Class selector */
.myClass { color: red; }

/* ID selector */
#myId { width: 300px; }
```

## Event Handling

### Register Event Handlers

```csharp
// Register a handler
ui.RegisterEventHandler("startGame", (element) =>
{
    Console.WriteLine("Starting game!");
    ui.HideUI();
    StartGame();
});

ui.RegisterEventHandler("showOptions", (element) =>
{
    ui.ShowUI("optionsMenu");
});

ui.RegisterEventHandler("quit", (element) =>
{
    Exit();
});
```

### Bind to HTML

```html
<button onclick="startGame">Play Game</button>
<button onclick="showOptions">Options</button>
<button onclick="quit">Quit</button>
```

### Available Events

- **`onclick`** - Mouse click
- **`onmouseover`** - Mouse enters element
- **`onmouseout`** - Mouse leaves element

## Complete Examples

### Main Menu

```csharp
string html = @"
<div id='mainMenu' class='menu'>
    <label id='title'>My Awesome Game</label>
    <button onclick='startGame'>New Game</button>
    <button onclick='loadGame'>Load Game</button>
    <button onclick='showOptions'>Options</button>
    <button onclick='showCredits'>Credits</button>
    <button onclick='quit'>Exit</button>
</div>
";

string css = @"
.menu {
    width: 400px;
    height: 500px;
    background-color: rgba(0, 0, 0, 0.8);
    padding: 20px;
    margin: 100px;
}

#title {
    width: 100%;
    height: 60px;
    color: #FFD700;
    font-size: 32px;
    text-align: center;
    margin: 20px;
}

button {
    width: 100%;
    height: 50px;
    background-color: #2196F3;
    color: white;
    border: 2px solid #0b7dda;
    margin: 10px;
    text-align: center;
}
";

ui.LoadUI("mainMenu", html, css);
ui.ShowUI("mainMenu");
```

### HUD (Heads-Up Display)

```csharp
string html = @"
<div id='hud'>
    <div id='healthBar'>
        <label>Health: 100</label>
    </div>
    <div id='scoreDisplay'>
        <label>Score: 0</label>
    </div>
    <div id='ammoCounter'>
        <label>Ammo: 30/120</label>
    </div>
</div>
";

string css = @"
#hud {
    width: 100%;
    height: 100%;
    position: absolute;
}

#healthBar {
    position: absolute;
    left: 10px;
    top: 10px;
    width: 200px;
    height: 40px;
    background-color: rgba(255, 0, 0, 0.7);
    padding: 10px;
}

#scoreDisplay {
    position: absolute;
    right: 10px;
    top: 10px;
    width: 150px;
    height: 40px;
    background-color: rgba(255, 215, 0, 0.7);
    padding: 10px;
}

#ammoCounter {
    position: absolute;
    right: 10px;
    bottom: 10px;
    width: 150px;
    height: 40px;
    background-color: rgba(128, 128, 128, 0.7);
    padding: 10px;
}

label {
    color: white;
    font-size: 18px;
}
";

ui.LoadUI("hud", html, css);
ui.ShowUI("hud");
```

### Options Menu

```csharp
string html = @"
<div id='optionsMenu' class='menu'>
    <label id='title'>Options</label>
    
    <div class='option'>
        <label>Master Volume</label>
        <button onclick='volDown'>-</button>
        <label id='volValue'>80%</label>
        <button onclick='volUp'>+</button>
    </div>
    
    <div class='option'>
        <label>Graphics Quality</label>
        <button onclick='gfxDown'>-</button>
        <label id='gfxValue'>High</label>
        <button onclick='gfxUp'>+</button>
    </div>
    
    <button onclick='saveOptions' class='saveButton'>Save</button>
    <button onclick='back'>Back</button>
</div>
";

string css = @"
.menu {
    width: 500px;
    background-color: rgba(0, 0, 0, 0.9);
    padding: 20px;
    margin: 50px;
}

#title {
    width: 100%;
    height: 50px;
    color: white;
    font-size: 28px;
    text-align: center;
    margin: 10px;
}

.option {
    width: 100%;
    height: 60px;
    margin: 10px;
    padding: 10px;
}

.option label {
    color: white;
}

.option button {
    width: 40px;
    height: 40px;
    background-color: #555;
    color: white;
    margin: 5px;
}

.saveButton {
    width: 100%;
    height: 50px;
    background-color: #4CAF50;
    color: white;
    margin: 10px;
}
";

ui.LoadUI("optionsMenu", html, css);
```

### Pause Menu

```csharp
string html = @"
<div id='pauseMenu'>
    <div class='overlay'></div>
    <div class='pausePanel'>
        <label>PAUSED</label>
        <button onclick='resume'>Resume</button>
        <button onclick='restart'>Restart</button>
        <button onclick='mainMenu'>Main Menu</button>
    </div>
</div>
";

string css = @"
.overlay {
    position: absolute;
    left: 0;
    top: 0;
    width: 100%;
    height: 100%;
    background-color: rgba(0, 0, 0, 0.5);
}

.pausePanel {
    position: absolute;
    left: 35%;
    top: 25%;
    width: 30%;
    background-color: rgba(50, 50, 50, 0.95);
    padding: 30px;
    border: 3px solid white;
}

.pausePanel label {
    width: 100%;
    height: 60px;
    color: white;
    font-size: 36px;
    text-align: center;
    margin: 20px;
}

.pausePanel button {
    width: 100%;
    height: 50px;
    background-color: #2196F3;
    color: white;
    margin: 10px;
}
";

ui.LoadUI("pauseMenu", html, css);
```

## Updating UI Dynamically

### Query Elements

```csharp
// Get element by ID
var healthLabel = ui.GetElementById("healthLabel");
if (healthLabel != null)
{
    healthLabel.TextContent = $"Health: {currentHealth}";
}

var scoreLabel = ui.GetElementById("scoreDisplay");
if (scoreLabel != null)
{
    scoreLabel.TextContent = $"Score: {score}";
}
```

### Show/Hide UI

```csharp
// Show a UI
ui.ShowUI("mainMenu");

// Hide current UI
ui.HideUI();

// Switch between UIs
ui.HideUI();
ui.ShowUI("pauseMenu");
```

### Unload UI

```csharp
ui.UnloadUI("mainMenu");
```

## Complete Game Integration

```csharp
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Mono3DGameEngine.Plugins;
using Mono3DGameEngine.Plugins.Examples;

public class UIGameDemo : Game
{
    private GraphicsDeviceManager graphics;
    private SpriteBatch spriteBatch;
    private PluginManager pluginManager;
    private UISystemPlugin ui;
    private PluginContext context;
    
    private int health = 100;
    private int score = 0;
    private bool isPaused = false;
    
    protected override void Initialize()
    {
        base.Initialize();
        
        // Setup plugin system
        pluginManager = new PluginManager();
        pluginManager.LoadPlugin(typeof(UISystemPlugin));
        pluginManager.InitializePlugins();
        
        var plugin = pluginManager.GetPlugin("ui-system");
        ui = plugin.Instance as UISystemPlugin;
        
        context = new PluginContext();
        context.SetSharedData("GraphicsDevice", GraphicsDevice);
    }
    
    protected override void LoadContent()
    {
        spriteBatch = new SpriteBatch(GraphicsDevice);
        
        // Load font
        ui.LoadFont("default", Content.Load<SpriteFont>("Fonts/Arial"));
        
        // Create UIs
        CreateMainMenu();
        CreateHUD();
        CreatePauseMenu();
        
        // Register event handlers
        RegisterEventHandlers();
        
        // Show main menu initially
        ui.ShowUI("mainMenu");
    }
    
    private void CreateMainMenu()
    {
        string html = @"
        <div class='menu'>
            <label id='title'>Space Shooter</label>
            <button onclick='startGame'>New Game</button>
            <button onclick='quit'>Exit</button>
        </div>";
        
        string css = @"
        .menu {
            width: 400px;
            background-color: rgba(0, 0, 0, 0.9);
            padding: 30px;
            margin: 150px;
        }
        #title {
            width: 100%;
            color: #00FF00;
            font-size: 32px;
            text-align: center;
            margin: 20px;
        }
        button {
            width: 100%;
            height: 50px;
            background-color: #4CAF50;
            color: white;
            margin: 10px;
        }";
        
        ui.LoadUI("mainMenu", html, css);
    }
    
    private void CreateHUD()
    {
        string html = @"
        <div id='hud'>
            <label id='healthLabel'>Health: 100</label>
            <label id='scoreLabel'>Score: 0</label>
        </div>";
        
        string css = @"
        #hud {
            width: 100%;
            height: 100%;
        }
        #healthLabel {
            position: absolute;
            left: 10px;
            top: 10px;
            color: #FF0000;
        }
        #scoreLabel {
            position: absolute;
            right: 10px;
            top: 10px;
            color: #FFD700;
        }";
        
        ui.LoadUI("hud", html, css);
    }
    
    private void CreatePauseMenu()
    {
        string html = @"
        <div class='pauseMenu'>
            <label>PAUSED</label>
            <button onclick='resume'>Resume</button>
            <button onclick='mainMenu'>Main Menu</button>
        </div>";
        
        string css = @"
        .pauseMenu {
            width: 300px;
            background-color: rgba(0, 0, 0, 0.95);
            padding: 30px;
            margin: 200px;
            border: 2px solid white;
        }
        label {
            width: 100%;
            color: white;
            font-size: 32px;
            text-align: center;
            margin: 20px;
        }
        button {
            width: 100%;
            height: 50px;
            background-color: #2196F3;
            color: white;
            margin: 10px;
        }";
        
        ui.LoadUI("pauseMenu", html, css);
    }
    
    private void RegisterEventHandlers()
    {
        ui.RegisterEventHandler("startGame", (e) => StartGame());
        ui.RegisterEventHandler("quit", (e) => Exit());
        ui.RegisterEventHandler("resume", (e) => ResumeGame());
        ui.RegisterEventHandler("mainMenu", (e) => ReturnToMainMenu());
    }
    
    private void StartGame()
    {
        health = 100;
        score = 0;
        isPaused = false;
        ui.ShowUI("hud");
    }
    
    private void ResumeGame()
    {
        isPaused = false;
        ui.ShowUI("hud");
    }
    
    private void ReturnToMainMenu()
    {
        isPaused = false;
        ui.ShowUI("mainMenu");
    }
    
    protected override void Update(GameTime gameTime)
    {
        float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
        
        // Handle pause
        var keyboard = Keyboard.GetState();
        if (keyboard.IsKeyDown(Keys.Escape) && !isPaused)
        {
            isPaused = true;
            ui.ShowUI("pauseMenu");
        }
        
        // Update plugins
        pluginManager.UpdatePlugins(deltaTime);
        
        if (!isPaused)
        {
            // Update game logic
            UpdateGameplay(deltaTime);
            UpdateHUD();
        }
        
        base.Update(gameTime);
    }
    
    private void UpdateGameplay(float deltaTime)
    {
        // Your game logic here
        score += 10;
        
        if (score % 1000 == 0)
        {
            health -= 10;
        }
    }
    
    private void UpdateHUD()
    {
        var healthLabel = ui.GetElementById("healthLabel");
        if (healthLabel != null)
        {
            healthLabel.TextContent = $"Health: {health}";
        }
        
        var scoreLabel = ui.GetElementById("scoreLabel");
        if (scoreLabel != null)
        {
            scoreLabel.TextContent = $"Score: {score}";
        }
    }
    
    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.CornflowerBlue);
        
        // Draw your game
        DrawGame();
        
        // Render UI (always last)
        ui.Render();
        
        base.Draw(gameTime);
    }
    
    private void DrawGame()
    {
        // Your game rendering here
    }
}
```

## Advanced Techniques

### Form Input

```csharp
string html = @"
<div class='form'>
    <label>Enter Your Name:</label>
    <input id='playerName' type='text'></input>
    <button onclick='submit'>Submit</button>
</div>";

ui.RegisterEventHandler("submit", (e) =>
{
    var input = ui.GetElementById("playerName");
    string playerName = input.TextContent;
    Console.WriteLine($"Player name: {playerName}");
});
```

### Dynamic Content

```csharp
// Create inventory UI dynamically
string BuildInventoryHTML(List<Item> items)
{
    var html = "<div class='inventory'>";
    foreach (var item in items)
    {
        html += $"<div class='item' onclick='useItem{item.Id}'>";
        html += $"<label>{item.Name}</label>";
        html += "</div>";
    }
    html += "</div>";
    return html;
}

string inventoryHTML = BuildInventoryHTML(playerInventory);
ui.LoadUI("inventory", inventoryHTML, inventoryCSS);
```

### Animations (via code)

```csharp
float fadeOpacity = 0f;
void FadeIn()
{
    var element = ui.GetElementById("fadePanel");
    fadeOpacity += 0.01f;
    element.ComputedStyle.Opacity = fadeOpacity;
}
```

## Best Practices

1. **Load fonts first** - UI won't render text without fonts
2. **Use IDs for dynamic elements** - Elements you need to update
3. **Use classes for styling** - Reusable styles
4. **Event handler names** - Use descriptive names
5. **Percentages for responsive** - Use % for flexible layouts
6. **Z-order** - Later elements render on top
7. **Performance** - Minimize UI updates in hot paths

## Limitations

- No complex layouts (flexbox, grid)
- Limited CSS pseudo-classes (only hover via code)
- No animations (must be scripted)
- Simple text rendering (no rich text)
- Fixed font per document

## Summary

The UI System Plugin provides:
- ✅ HTML-based UI structure
- ✅ CSS styling support
- ✅ Event binding system
- ✅ Interactive elements
- ✅ Multiple UI documents
- ✅ Dynamic updates
- ✅ Easy integration

Perfect for creating game menus, HUDs, and interactive interfaces!
