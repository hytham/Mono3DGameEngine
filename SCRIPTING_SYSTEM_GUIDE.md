# Scripting System Guide

## Overview

The Mono3DGameEngine supports two powerful scripting approaches:

1. **Visual Scripting** - Node-based visual programming (similar to Unreal Blueprints)
2. **Lua Scripting** - Text-based scripting using the Lua programming language

Both systems provide full access to game objects, components, and engine features, allowing you to create complex gameplay logic without recompiling your game.

## Table of Contents

1. [Visual Scripting](#visual-scripting)
   - [Creating Visual Scripts](#creating-visual-scripts)
   - [Available Nodes](#available-nodes)
   - [Connecting Nodes](#connecting-nodes)
   - [Variables](#variables)
   - [Execution Flow](#execution-flow)
2. [Lua Scripting](#lua-scripting)
   - [Creating Lua Scripts](#creating-lua-scripts)
   - [Script Lifecycle](#script-lifecycle)
   - [Engine API](#engine-api)
   - [Accessing Game Objects](#accessing-game-objects)
3. [Script Manager](#script-manager)
4. [Examples](#examples)
5. [Best Practices](#best-practices)

---

## Visual Scripting

Visual scripting allows you to create game logic by connecting nodes in a graph, making it accessible to non-programmers and great for rapid prototyping.

### Creating Visual Scripts

```csharp
using Mono3DGameEngine.Scripting;
using Mono3DGameEngine.Scripting.Visual;

// Create a new visual script
var script = new VisualScript("PlayerController");

// Add event node
var onUpdate = script.AddNode<OnUpdateNode>();

// Add logic nodes
var getDeltaTime = onUpdate; // OnUpdateNode has Delta Time output
var multiply = script.AddNode<MultiplyNode>();
var getVariable = new GetVariableNode("Speed");
script.AddNode(getVariable);

// Connect nodes
script.Connect(onUpdate, "Out", multiply, "In");
script.Connect(getVariable, "Value", multiply, "A");
script.Connect(onUpdate, "Delta Time", multiply, "B");

// Set default variables
script.SetDefaultVariable("Speed", 5.0f);

// Create executor
var executor = new VisualScriptExecutor(script, gameObject);
executor.Start();
```

### Available Nodes

#### Event Nodes

**OnStartNode** - Called when script starts
```csharp
var onStart = script.AddNode<OnStartNode>();
// Outputs: "Out" (execution)
```

**OnUpdateNode** - Called every frame
```csharp
var onUpdate = script.AddNode<OnUpdateNode>();
// Outputs: "Out" (execution), "Delta Time" (float)
```

#### Flow Control Nodes

**BranchNode** - Conditional execution
```csharp
var branch = script.AddNode<BranchNode>();
// Inputs: "In" (exec), "Condition" (bool)
// Outputs: "True" (exec), "False" (exec)
```

**SequenceNode** - Execute multiple flows in order
```csharp
var sequence = new SequenceNode(outputs: 3);
script.AddNode(sequence);
// Inputs: "In" (exec)
// Outputs: "Then 0", "Then 1", "Then 2" (exec)
```

**ForLoopNode** - Loop execution
```csharp
var forLoop = script.AddNode<ForLoopNode>();
// Inputs: "In" (exec), "First Index" (int), "Last Index" (int)
// Outputs: "Loop Body" (exec), "Completed" (exec), "Index" (int)
```

#### Math Nodes

```csharp
var add = script.AddNode<AddNode>();        // A + B
var subtract = script.AddNode<SubtractNode>(); // A - B
var multiply = script.AddNode<MultiplyNode>(); // A * B
var divide = script.AddNode<DivideNode>();     // A / B

// All math nodes:
// Inputs: "A" (float), "B" (float)
// Outputs: "Result" (float)
```

#### Comparison Nodes

```csharp
var greater = script.AddNode<GreaterThanNode>(); // A > B
var less = script.AddNode<LessThanNode>();       // A < B
var equals = script.AddNode<EqualsNode>();       // A == B

// All comparison nodes:
// Inputs: "A" (float), "B" (float)
// Outputs: "Result" (bool)
```

#### Variable Nodes

```csharp
var getVar = new GetVariableNode("PlayerHealth");
script.AddNode(getVar);
// Outputs: "Value" (object)

var setVar = new SetVariableNode("PlayerHealth");
script.AddNode(setVar);
// Inputs: "In" (exec), "Value" (object)
// Outputs: "Out" (exec)
```

#### Vector3 Nodes

```csharp
var makeVec = script.AddNode<MakeVector3Node>();
// Inputs: "X" (float), "Y" (float), "Z" (float)
// Outputs: "Vector" (Vector3)

var breakVec = script.AddNode<BreakVector3Node>();
// Inputs: "Vector" (Vector3)
// Outputs: "X" (float), "Y" (float), "Z" (float)
```

#### Debug Nodes

```csharp
var print = script.AddNode<PrintNode>();
// Inputs: "In" (exec), "Message" (string)
// Outputs: "Out" (exec)
```

### Connecting Nodes

```csharp
// Connect execution flow
script.Connect(sourceNode, "Out", targetNode, "In");

// Connect data
script.Connect(sourceNode, "Result", targetNode, "A");

// Disconnect
script.Disconnect(node, "PinName");
```

### Variables

```csharp
// Set default variables (available at script start)
script.SetDefaultVariable("Health", 100f);
script.SetDefaultVariable("Speed", 5f);
script.SetDefaultVariable("IsAlive", true);

// Access variables at runtime
var executor = new VisualScriptExecutor(script);
executor.Context.SetVariable("Health", 75f);
float health = executor.Context.GetVariable<float>("Health");
```

### Complete Visual Script Example

```csharp
// Create a movement script
var script = new VisualScript("SimpleMovement");

// Event: On Update
var onUpdate = script.AddNode<OnUpdateNode>();

// Get speed variable
var getSpeed = new GetVariableNode("Speed");
script.AddNode(getSpeed);

// Multiply speed by delta time
var multiply = script.AddNode<MultiplyNode>();

// Get current position
var getPos = new GetVariableNode("Position");
script.AddNode(getPos);

// Add movement
var addPos = script.AddNode<AddNode>();

// Set new position
var setPos = new SetVariableNode("Position");
script.AddNode(setPos);

// Print debug info
var print = script.AddNode<PrintNode>();

// Connect everything
script.Connect(onUpdate, "Out", multiply, "In");
script.Connect(getSpeed, "Value", multiply, "A");
script.Connect(onUpdate, "Delta Time", multiply, "B");

script.Connect(multiply, "Out", addPos, "In");
script.Connect(getPos, "Value", addPos, "A");
script.Connect(multiply, "Result", addPos, "B");

script.Connect(addPos, "Out", setPos, "In");
script.Connect(addPos, "Result", setPos, "Value");

script.Connect(setPos, "Out", print, "In");

// Set defaults
script.SetDefaultVariable("Speed", 10f);
script.SetDefaultVariable("Position", 0f);

// Execute
var executor = new VisualScriptExecutor(script);
executor.Start();
executor.Update(0.016f); // 60 FPS
```

---

## Lua Scripting

Lua scripting provides a flexible text-based scripting solution for gameplay logic.

### Creating Lua Scripts

#### Method 1: From File

Create a file `player_movement.lua`:
```lua
-- player_movement.lua

-- Called when script initializes
function Init()
    speed = 5.0
    position = Vector3_New(0, 0, 0)
    print("Player script initialized!")
end

-- Called every frame
function Update(dt)
    -- Move forward
    position.z = position.z + speed * dt
    
    -- Log position every second
    if math.floor(GetTime()) % 1 == 0 then
        LogInfo("Position: ", position.z)
    end
end

-- Called when script is destroyed
function OnDestroy()
    print("Player script destroyed!")
end
```

Load in C#:
```csharp
using Mono3DGameEngine.Scripting;
using Mono3DGameEngine.Scripting.Lua;

var scriptManager = new ScriptManager();
var luaScript = scriptManager.AddLuaScript("Scripts/player_movement.lua", playerObject);
scriptManager.Initialize();

// Update in game loop
scriptManager.Update(deltaTime);
```

#### Method 2: From String

```csharp
string luaCode = @"
function Init()
    health = 100
    print('Health initialized to', health)
end

function Update(dt)
    -- Regenerate health
    health = math.min(health + 5 * dt, 100)
end

function TakeDamage(amount)
    health = health - amount
    LogWarning('Took damage! Health:', health)
    return health
end
";

var luaScript = scriptManager.AddLuaScriptFromString(luaCode, gameObject);
```

### Script Lifecycle

Lua scripts have three main lifecycle methods:

1. **Init()** - Called once when the script is initialized
2. **Update(deltaTime)** - Called every frame
3. **OnDestroy()** - Called when the script is destroyed

```lua
function Init()
    -- Initialize variables
    -- Set up state
end

function Update(dt)
    -- Per-frame logic
    -- dt is delta time in seconds
end

function OnDestroy()
    -- Cleanup
    -- Save state
end
```

### Engine API

The following functions are available in Lua scripts:

#### Math Functions
```lua
-- Standard math
result = math_sin(angle)
result = math_cos(angle)
result = math_sqrt(value)
result = math_abs(value)
result = math_floor(value)
result = math_ceil(value)
result = math_random()
```

#### Vector3 Operations
```lua
-- Create vector
local vec = Vector3_New(x, y, z)
local vec = Vector3_New(1.0, 2.0, 3.0)

-- Get length
local length = Vector3_Length(vec)

-- Normalize
local normalized = Vector3_Normalize(vec)
```

#### Random Functions
```lua
-- Random float between min and max
local value = RandomFloat(0.0, 10.0)

-- Random integer between min and max
local value = RandomInt(1, 100)
```

#### Logging
```lua
LogInfo("Information message", variable)
LogWarning("Warning message", value)
LogError("Error message")
print("Standard output")  -- Also available
```

#### Time
```lua
-- Get current time in seconds
local time = GetTime()
```

### Accessing Game Objects

```csharp
// In C#, set up the script with owner
var luaScript = new LuaScriptComponent("my_script.lua", gameObject);
luaScript.SetVariable("myCustomValue", 42);
luaScript.Initialize();

// Call custom function from Lua
var result = luaScript.CallScriptFunction("CustomFunction", arg1, arg2);
```

```lua
-- In Lua, access owner
function Init()
    -- self is automatically set to the owner object
    print("My owner:", self)
end

-- Custom functions can be called from C#
function CustomFunction(arg1, arg2)
    LogInfo("Called with:", arg1, arg2)
    return arg1 + arg2
end
```

### Complete Lua Script Example

```lua
-- enemy_ai.lua

-- State machine
local state = "patrol"
local patrolPoints = {}
local currentPointIndex = 1
local detectionRadius = 10.0
local attackRadius = 2.0
local health = 100
local patrolSpeed = 2.0
local chaseSpeed = 5.0

function Init()
    -- Initialize patrol points
    patrolPoints[1] = Vector3_New(0, 0, 0)
    patrolPoints[2] = Vector3_New(10, 0, 0)
    patrolPoints[3] = Vector3_New(10, 0, 10)
    patrolPoints[4] = Vector3_New(0, 0, 10)
    
    LogInfo("Enemy AI initialized with health:", health)
end

function Update(dt)
    if health <= 0 then
        state = "dead"
        return
    end
    
    if state == "patrol" then
        UpdatePatrol(dt)
    elseif state == "chase" then
        UpdateChase(dt)
    elseif state == "attack" then
        UpdateAttack(dt)
    end
end

function UpdatePatrol(dt)
    -- Move towards current patrol point
    -- (Simplified - in real script, would use actual position)
    
    -- Check for player
    local playerDistance = RandomFloat(0, 15)  -- Placeholder
    if playerDistance < detectionRadius then
        state = "chase"
        LogInfo("Player detected! Chasing...")
    end
end

function UpdateChase(dt)
    -- Chase player
    local playerDistance = RandomFloat(0, 15)  -- Placeholder
    
    if playerDistance < attackRadius then
        state = "attack"
        LogInfo("In attack range!")
    elseif playerDistance > detectionRadius * 1.5 then
        state = "patrol"
        LogInfo("Lost player, returning to patrol")
    end
end

function UpdateAttack(dt)
    -- Attack player
    LogInfo("Attacking!")
    
    -- Check distance
    local playerDistance = RandomFloat(0, 5)  -- Placeholder
    if playerDistance > attackRadius then
        state = "chase"
    end
end

function TakeDamage(amount)
    health = health - amount
    LogWarning("Enemy took", amount, "damage! Health:", health)
    
    if health <= 0 then
        OnDeath()
    end
    
    return health
end

function OnDeath()
    LogInfo("Enemy died!")
    state = "dead"
end

function OnDestroy()
    LogInfo("Enemy AI destroyed")
end
```

---

## Script Manager

The Script Manager handles both visual and Lua scripts.

```csharp
using Mono3DGameEngine.Scripting;

// Create manager
var scriptManager = new ScriptManager();

// Add visual scripts
var visualScript = new VisualScript("MyScript");
// ... configure visual script ...
var executor = scriptManager.AddVisualScript(visualScript, owner);

// Add Lua scripts
var luaScript = scriptManager.AddLuaScript("path/to/script.lua", owner);

// Initialize all scripts
scriptManager.Initialize();

// Update all scripts (call every frame)
scriptManager.Update(deltaTime);

// Reload all Lua scripts (useful for development)
scriptManager.ReloadAllLuaScripts();

// Remove scripts
scriptManager.RemoveVisualScript(executor);
scriptManager.RemoveLuaScript(luaScript);

// Clear all scripts
scriptManager.Clear();
```

---

## Examples

### Example 1: Visual Script - Simple Counter

```csharp
var script = new VisualScript("Counter");

// On Start: Initialize counter
var onStart = script.AddNode<OnStartNode>();
var setCounter = new SetVariableNode("Counter");
script.AddNode(setCounter);
script.Connect(onStart, "Out", setCounter, "In");

// On Update: Increment counter
var onUpdate = script.AddNode<OnUpdateNode>();
var getCounter = new GetVariableNode("Counter");
var addOne = script.AddNode<AddNode>();
var setNewCounter = new SetVariableNode("Counter");
var print = script.AddNode<PrintNode>();

script.AddNode(getCounter);
script.AddNode(setNewCounter);

script.Connect(onUpdate, "Out", addOne, "In");
script.Connect(getCounter, "Value", addOne, "A");
// addOne's "B" input defaults to 1.0

script.Connect(addOne, "Out", setNewCounter, "In");
script.Connect(addOne, "Result", setNewCounter, "Value");

script.Connect(setNewCounter, "Out", print, "In");

script.SetDefaultVariable("Counter", 0f);

var executor = new VisualScriptExecutor(script);
executor.Start();
```

### Example 2: Lua Script - Power-up Collector

```lua
-- powerup_collector.lua

local powerups = {}
local score = 0

function Init()
    LogInfo("Power-up collector initialized!")
end

function Update(dt)
    -- Check for nearby powerups (simplified)
    CheckNearbyPowerups()
end

function CheckNearbyPowerups()
    -- Placeholder for actual collision detection
    if RandomFloat(0, 1) > 0.99 then
        CollectPowerup("speed")
    end
end

function CollectPowerup(type)
    score = score + 10
    LogInfo("Collected", type, "powerup! Score:", score)
    
    -- Apply effect
    if type == "health" then
        ApplyHealthBoost()
    elseif type == "speed" then
        ApplySpeedBoost()
    elseif type == "shield" then
        ApplyShield()
    end
end

function ApplyHealthBoost()
    LogInfo("Health restored!")
end

function ApplySpeedBoost()
    LogInfo("Speed increased!")
end

function ApplyShield()
    LogInfo("Shield activated!")
end

function GetScore()
    return score
end

function OnDestroy()
    LogInfo("Final score:", score)
end
```

### Example 3: Combined System - Game Controller

```csharp
public class GameController
{
    private ScriptManager scriptManager;
    
    public void Initialize()
    {
        scriptManager = new ScriptManager();
        
        // Visual script for UI logic
        var uiScript = CreateUIScript();
        scriptManager.AddVisualScript(uiScript);
        
        // Lua script for game rules
        scriptManager.AddLuaScript("Scripts/game_rules.lua");
        
        scriptManager.Initialize();
    }
    
    private VisualScript CreateUIScript()
    {
        var script = new VisualScript("UI_Controller");
        
        // On Update: Check game state
        var onUpdate = script.AddNode<OnUpdateNode>();
        var getScore = new GetVariableNode("Score");
        var greater = script.AddNode<GreaterThanNode>();
        var branch = script.AddNode<BranchNode>();
        var printWin = script.AddNode<PrintNode>();
        
        script.AddNode(getScore);
        
        // If score > 100, win
        script.Connect(onUpdate, "Out", branch, "In");
        script.Connect(getScore, "Value", greater, "A");
        // Set 100 as comparison value
        script.Connect(greater, "Result", branch, "Condition");
        script.Connect(branch, "True", printWin, "In");
        
        script.SetDefaultVariable("Score", 0f);
        
        return script;
    }
    
    public void Update(float deltaTime)
    {
        scriptManager.Update(deltaTime);
    }
}
```

---

## Best Practices

### Visual Scripting

1. **Keep graphs organized** - Use consistent node placement
2. **Comment complex logic** - Use Print nodes for debugging
3. **Limit graph size** - Break large scripts into smaller ones
4. **Use variables** - Avoid hardcoding values
5. **Test incrementally** - Build and test small sections

### Lua Scripting

1. **Follow naming conventions** - Use lowercase_with_underscores
2. **Comment your code** - Explain complex logic
3. **Error handling** - Check for nil values
4. **Performance** - Avoid creating tables in Update()
5. **Hot reload** - Use ReloadScript() during development

### General

1. **Choose the right tool**:
   - Visual scripts: Simple logic, quick prototyping, non-programmers
   - Lua scripts: Complex logic, AI behavior, experienced scripters

2. **Optimize performance**:
   - Minimize work in Update()
   - Cache frequently accessed values
   - Use events instead of polling when possible

3. **Debugging**:
   - Use Print/LogInfo for debugging
   - Check script errors in console
   - Use hot reload for rapid iteration

4. **Organization**:
   - Keep scripts in organized folders
   - Use descriptive names
   - Document script dependencies

---

## Integration with NLua/MoonSharp

For production use, integrate a full Lua interpreter:

### Using NLua

```bash
dotnet add package NLua
```

```csharp
using NLua;

public class FullLuaScript
{
    private NLua.Lua lua;
    
    public void Initialize()
    {
        lua = new NLua.Lua();
        lua.LoadCLRPackage();
        
        // Register engine functions
        lua.DoString(@"
            function Update(dt)
                -- Full Lua support!
            end
        ");
    }
    
    public void Update(float deltaTime)
    {
        var updateFunc = lua["Update"] as LuaFunction;
        updateFunc?.Call(deltaTime);
    }
}
```

### Using MoonSharp

```bash
dotnet add package MoonSharp
```

```csharp
using MoonSharp.Interpreter;

public class MoonSharpScript
{
    private Script script;
    
    public void Initialize()
    {
        script = new Script();
        
        // Register types
        UserData.RegisterType<Vector3>();
        
        // Load script
        script.DoFile("game_script.lua");
    }
    
    public void CallFunction(string name, params object[] args)
    {
        script.Call(script.Globals[name], args);
    }
}
```

---

## Troubleshooting

### Visual Scripts Not Executing

- Ensure `executor.Start()` is called
- Check node connections are correct
- Verify variables are initialized

### Lua Scripts Not Running

- Check file path is correct
- Ensure `Initialize()` is called
- Check console for Lua errors

### Performance Issues

- Profile scripts to find bottlenecks
- Reduce Update() frequency if possible
- Consider moving complex logic to C#

---

For more examples and API details, see the [API Reference](API_REFERENCE.md) and [Framework Summary](FRAMEWORK_SUMMARY.md).
