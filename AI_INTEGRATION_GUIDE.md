# AI & LLM Integration Guide

## 🤖 Welcome to AI-First Game Development!

The Mono3D Game Engine natively integrates AI and Large Language Models (LLMs) as first-class citizens, enabling revolutionary game experiences with intelligent NPCs, dynamic dialogue, procedural content generation, and adaptive gameplay.

---

## 🚀 Quick Start

### 1. Setup AI Provider

```csharp
using Mono3DGameEngine.AI;

// Option 1: OpenAI (GPT-4, GPT-3.5) - Cloud, paid
AIProviderFactory.CreateOpenAIProvider("your-api-key", "gpt-4");

// Option 2: Anthropic (Claude) - Cloud, paid
AIProviderFactory.CreateAnthropicProvider("your-api-key", "claude-3-5-sonnet-20241022");

// Option 3: Ollama (Local LLMs) - FREE, private, offline! ⭐
AIProviderFactory.CreateOllamaProvider("llama2");
// Supports: llama2, mistral, phi, codellama, gemma, and more!

// Option 4: Mock Provider (for testing without any setup)
AIProviderFactory.CreateMockProvider();
```

### 2. Create an AI-Powered NPC

```csharp
using Mono3DGameEngine.AI;

// Simple way
var npc = AIFactory.CreateVillager("Tom");
sceneManager.CurrentScene.AddGameObject(npc);

// Talk to the NPC
var aiNpc = npc.GetComponent<AINpc>();
string response = await aiNpc.InteractAsync("Hello! What do you do here?");
Console.WriteLine(response);
```

### 3. That's It!

Your NPC now has:
- ✅ **AI Brain** - Makes intelligent decisions
- ✅ **Dynamic Dialogue** - Natural conversations
- ✅ **Memory** - Remembers interactions
- ✅ **Personality** - Unique character traits

---

## 🎮 Core AI Systems

### 1. AI Brain - Decision Making

The **AIBrain** component gives NPCs the ability to think and make decisions:

```csharp
var character = new GameObject("Knight");
var brain = character.AddComponent<AIBrain>();

// Configure personality
brain.Personality = "brave and honorable";
brain.Goal = "protect the village";

// Teach the AI
brain.Learn("I am skilled with a sword");
brain.Learn("I protect innocent people");

// Let the AI think
string decision = await brain.ThinkAsync("A dragon approaches the village!");
Console.WriteLine(decision);
// Output: "I must rally the guards and prepare defenses!"

// Ask specific questions
string response = await brain.AskAsync("What is your purpose?");
```

**Events:**
- `OnThought` - Triggered when AI generates a thought
- `OnDecision` - Triggered when AI makes a decision

### 2. Dialogue System - Natural Conversations

The **DialogueSystem** enables dynamic, context-aware conversations:

```csharp
var npc = new GameObject("Merchant");
var dialogue = npc.AddComponent<DialogueSystem>();

// Configure character
dialogue.CharacterName = "Marcus";
dialogue.CharacterBackground = "a shrewd merchant who values profit";

// Start conversation
dialogue.StartConversation("trading");

// Player speaks
string response1 = await dialogue.SpeakAsync("What are you selling?");
// Response: "Ah, welcome! I have the finest wares in the realm..."

string response2 = await dialogue.SpeakAsync("How much for that sword?");
// Response: "That beauty? 500 gold pieces, but for you, 450."

// NPC initiates dialogue
string greeting = await dialogue.SayAsync("A new customer approaches");
// Response: "Well met, traveler! Looking to make a purchase?"

// End conversation
dialogue.EndConversation();
```

**Events:**
- `OnDialogueReceived` - When AI generates dialogue
- `OnConversationStarted` - When conversation begins
- `OnConversationEnded` - When conversation ends

### 3. AI Memory - Persistent Context

The **AIMemory** component allows NPCs to remember events and interactions:

```csharp
var npc = new GameObject("Guard");
var memory = npc.AddComponent<AIMemory>();

// Remember different types of information
memory.Remember("Saw a suspicious figure near the gate", MemoryType.Observation);
memory.RememberInteraction("Player", "Asked about the missing sword", 0.8f);
memory.RememberEmotion("anger", "Someone stole from the armory", 0.9f);
memory.RememberGoalAchieved("Caught the thief", 1.0f);

// Recall memories
var recent = memory.RecallRecent(5);
var important = memory.RecallImportant(3);
var interactions = memory.RecallByType(MemoryType.Interaction, 10);

// Search memories
var swordMemories = memory.SearchMemories("sword");

// Get summary
string summary = memory.GetMemorySummary();
Console.WriteLine(summary);
```

**Memory Types:**
- `Observation` - Things seen or noticed
- `Interaction` - Interactions with others
- `Goal` - Goals achieved or failed
- `Emotion` - Emotional events
- `Knowledge` - Learned facts
- `Location` - Places visited
- `Event` - General events

---

## 🎭 Complete AI NPC

The **AINpc** component combines all AI systems into one powerful package:

```csharp
var npc = AIFactory.CreateVillager("Sarah");
var aiNpc = npc.GetComponent<AINpc>();

// Configure
aiNpc.Name = "Sarah";
aiNpc.Role = "villager";
aiNpc.Personality = "kind and helpful";
aiNpc.AwarenessRadius = 10f;

// Interact
string response = await aiNpc.InteractAsync("Can you help me?");

// Make AI decide what to do
string decision = await aiNpc.DecideActionAsync("It's getting dark");

// NPC observes the world
aiNpc.Observe("The sun is setting");
aiNpc.Observe("Strange noises come from the forest");

// React to events
string reaction = await aiNpc.ReactToAsync("A wolf howls in the distance");

// Get state
string state = aiNpc.GetStateSummary();
```

**Built-in NPC Types:**
```csharp
var villager = AIFactory.CreateVillager("Tom");      // Friendly helper
var merchant = AIFactory.CreateMerchant("Marcus");   // Trades items
var guard = AIFactory.CreateGuard("Garrett");        // Protects areas
var quest = AIFactory.CreateQuestGiver("Oracle");    // Gives quests
var companion = AIFactory.CreateCompanion("Luna");   // Follows player
var enemy = AIFactory.CreateAIEnemy("Goblin", "goblin"); // Hostile AI
```

---

## 🌲 Behavior Trees

Create complex AI behaviors with behavior trees:

```csharp
using Mono3DGameEngine.AI.Behaviors;

// Build behavior tree
var tree = new BehaviorTree(
    new SelectorNode(
        // Try to attack if player nearby
        new SequenceNode(
            new ConditionNode(tree => tree.GetValue<bool>("playerNearby")),
            new ActionNode(tree => {
                Console.WriteLine("Attacking player!");
                return NodeStatus.Success;
            })
        ),
        // Otherwise patrol
        new ActionNode(tree => {
            Console.WriteLine("Patrolling...");
            return NodeStatus.Running;
        })
    )
);

// Add to game object
var enemy = new GameObject("Enemy");
var behaviorTree = enemy.AddComponent<BehaviorTree>(tree.RootNode);
behaviorTree.Start();

// Use blackboard for shared data
behaviorTree.SetValue("playerNearby", true);
bool isNearby = behaviorTree.GetValue<bool>("playerNearby");
```

**Node Types:**
- `SelectorNode` - Tries children until one succeeds
- `SequenceNode` - Runs children until one fails
- `ConditionNode` - Checks a condition
- `ActionNode` - Performs an action
- `AIDecisionNode` - Uses LLM to make decisions!

**AI-Powered Decisions:**
```csharp
var aiNode = new AIDecisionNode(
    "Should I flee or fight the approaching dragon?",
    provider
);

var tree = new BehaviorTree(aiNode);
```

---

## 🎨 Procedural Content Generation

Generate game content dynamically with AI:

```csharp
using Mono3DGameEngine.AI.ContentGeneration;

var generator = new AIContentGenerator();

// Generate character backstory
string backstory = await generator.GenerateCharacterBackstoryAsync(
    "Elara the Mage", 
    "powerful wizard"
);

// Generate quests
var quest = await generator.GenerateQuestAsync("dragon slaying", DifficultyLevel.Hard);
Console.WriteLine($"Quest: {quest.Title}");
Console.WriteLine($"Description: {quest.Description}");
foreach (var obj in quest.Objectives)
    Console.WriteLine($"- {obj}");

// Generate item descriptions
string itemDesc = await generator.GenerateItemDescriptionAsync(
    "Flaming Sword", 
    "legendary weapon"
);

// Generate locations
string location = await generator.GenerateLocationDescriptionAsync(
    "Ancient Temple", 
    "ruins"
);

// Generate enemies
var enemy = await generator.GenerateEnemyAsync("dragon", 50);
Console.WriteLine($"Name: {enemy.Name}");
Console.WriteLine($"Health: {enemy.Health}");
Console.WriteLine($"Attack: {enemy.Attack}");

// Generate dialogue options
var dialogueOptions = await generator.GenerateDialogueLinesAsync(
    "greeting a stranger in a tavern", 
    3
);

// Generate puzzles
var puzzle = await generator.GeneratePuzzleAsync("ancient riddles");
Console.WriteLine($"Riddle: {puzzle.Question}");
Console.WriteLine($"Answer: {puzzle.Answer}");
```

---

## 💡 Practical Examples

### Example 1: Quest Giver NPC

```csharp
public class QuestGiverExample
{
    public async Task CreateQuestGiver()
    {
        // Create NPC
        var oracle = AIFactory.CreateQuestGiver("Oracle");
        var npc = oracle.GetComponent<AINpc>();
        
        // Generate a quest
        var generator = new AIContentGenerator();
        var quest = await generator.GenerateQuestAsync(
            "retrieve ancient artifact", 
            DifficultyLevel.Medium
        );
        
        // Store quest in memory
        npc.Memory.Remember($"Quest available: {quest.Title}", MemoryType.Knowledge, 1.0f);
        
        // Start conversation
        string greeting = await npc.InteractAsync();
        // "Greetings, brave adventurer. I have a task for you..."
        
        string questInfo = await npc.Dialogue.SpeakAsync("What quest do you have?");
        // Will reference the generated quest
    }
}
```

### Example 2: Dynamic Companion

```csharp
public class CompanionExample
{
    private AINpc companion;
    
    public async Task CreateCompanion()
    {
        var obj = AIFactory.CreateCompanion("Luna");
        companion = obj.GetComponent<AINpc>();
        
        // Companion learns about player
        companion.Brain.Learn("I travel with a brave warrior");
        companion.Brain.Learn("I am skilled in healing magic");
    }
    
    public async Task Update()
    {
        // Companion observes the world
        if (playerHealth < 0.3f)
        {
            companion.Observe("My ally is wounded badly");
            string decision = await companion.DecideActionAsync(
                "Player health is low"
            );
            // AI might decide: "I should cast a healing spell"
        }
        
        // Companion makes comments
        if (foundTreasure)
        {
            string comment = await companion.Dialogue.SayAsync(
                "We found treasure"
            );
            // "Excellent find! This will serve us well."
        }
    }
}
```

### Example 3: Adaptive Enemy AI

```csharp
public class AdaptiveEnemy
{
    private AINpc enemy;
    private int playerDefeats = 0;
    
    public async Task CreateEnemy()
    {
        var obj = AIFactory.CreateAIEnemy("Goblin Chief", "goblin");
        enemy = obj.GetComponent<AINpc>();
        
        enemy.Brain.Personality = "cunning and adaptive";
    }
    
    public async Task OnPlayerDefeated()
    {
        playerDefeats++;
        
        // Enemy learns from victories
        enemy.Brain.Learn($"I have defeated the player {playerDefeats} times");
        
        if (playerDefeats >= 3)
        {
            // AI adapts strategy
            string newStrategy = await enemy.Brain.ThinkAsync(
                "The player keeps losing. What should I do differently?"
            );
            // AI might suggest: "Perhaps I should taunt them less and offer advice"
        }
    }
}
```

### Example 4: Living World NPCs

```csharp
public class LivingWorldExample
{
    public async Task CreateLivingVillage()
    {
        // Create interconnected NPCs
        var blacksmith = AIFactory.CreateVillager("Brorn the Smith");
        var innkeeper = AIFactory.CreateVillager("Mira");
        var guard = AIFactory.CreateGuard("Captain Stone");
        
        // NPCs know about each other
        blacksmith.GetComponent<AINpc>().Brain.Learn("Mira runs the inn");
        blacksmith.GetComponent<AINpc>().Brain.Learn("Captain Stone protects us");
        
        innkeeper.GetComponent<AINpc>().Brain.Learn("Brorn repairs weapons");
        
        // They react to world events
        var dragon = "A dragon attacked";
        blacksmith.GetComponent<AINpc>().Observe(dragon);
        innkeeper.GetComponent<AINpc>().Observe(dragon);
        guard.GetComponent<AINpc>().Observe(dragon);
        
        // Each reacts differently based on personality
        var blacksmithReaction = await blacksmith.GetComponent<AINpc>()
            .ReactToAsync(dragon);
        // "I'll forge weapons to fight the beast!"
        
        var innkeeperReaction = await innkeeper.GetComponent<AINpc>()
            .ReactToAsync(dragon);
        // "We should take shelter in the inn's basement!"
    }
}
```

---

## ⚙️ Configuration

### AI Request Options

Fine-tune AI responses:

```csharp
var options = new AIRequestOptions
{
    Temperature = 0.7f,      // 0.0 = deterministic, 1.0 = creative
    MaxTokens = 500,         // Maximum response length
    TopP = 1.0f,            // Nucleus sampling
    SystemPrompt = "You are a wise wizard",
    StopSequences = new[] { "\n\n", "END" }
};

string response = await provider.GenerateTextAsync("Tell me a tale", options);
```

### Memory Configuration

```csharp
var memory = npc.AddComponent<AIMemory>();
memory.MaxMemories = 200;          // Keep last 200 memories
memory.ForgetThreshold = 0.1f;     // Forget memories below 0.1 importance
```

### Behavior Tree Update Rate

```csharp
var tree = npc.GetComponent<BehaviorTree>();
tree.UpdateInterval = 0.5f;  // Update every 0.5 seconds
```

---

## 🎯 Best Practices

### 1. **Use Mock Provider for Development**
```csharp
// During development, use mock to avoid API costs
AIProviderFactory.CreateMockProvider();

// Switch to real provider for production
AIProviderFactory.CreateOpenAIProvider(apiKey);
```

### 2. **Cache AI Responses**
```csharp
// Don't generate the same content repeatedly
private Dictionary<string, string> _responseCache = new();

public async Task<string> GetCachedResponse(string key, Func<Task<string>> generator)
{
    if (!_responseCache.ContainsKey(key))
        _responseCache[key] = await generator();
    return _responseCache[key];
}
```

### 3. **Rate Limit AI Calls**
```csharp
private float _aiCooldown = 0f;
private const float AI_COOLDOWN_TIME = 2f;

public override void Update(GameTime gameTime)
{
    _aiCooldown -= (float)gameTime.ElapsedGameTime.TotalSeconds;
    
    if (_aiCooldown <= 0f && shouldThink)
    {
        _ = brain.ThinkAsync();
        _aiCooldown = AI_COOLDOWN_TIME;
    }
}
```

### 4. **Handle Async Properly**
```csharp
// DON'T block the game thread
var response = brain.AskAsync("question").Result; // BAD!

// DO use async/await
string response = await brain.AskAsync("question"); // GOOD!

// Or fire-and-forget with error handling
_ = Task.Run(async () => 
{
    try 
    {
        var result = await brain.AskAsync("question");
        ProcessResult(result);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"AI Error: {ex.Message}");
    }
});
```

### 5. **Provide Good Context**
```csharp
// Vague - poor results
await brain.ThinkAsync("something happened");

// Specific - better results
await brain.ThinkAsync(
    "Player health: 30/100, Enemy nearby, " +
    "Location: Dark Forest, Time: Night"
);
```

---

## 🔌 Multiple AI Providers

Use different providers for different tasks:

```csharp
// Register multiple providers
AIProviderFactory.CreateOpenAIProvider(openaiKey, "gpt-3.5-turbo");
AIProviderFactory.CreateAnthropicProvider(claudeKey);
AIProviderFactory.CreateOllamaProvider("llama2");

// Set default provider
AIProviderFactory.SetDefaultProvider("ollama"); // Use local by default

// Use specific provider for specific NPCs
var questNpc = new GameObject("Oracle");
// Important quests use Claude
AIProviderFactory.SetDefaultProvider("anthropic");
var brain1 = questNpc.AddComponent<AIBrain>();

// Regular NPCs use local Ollama (free!)
AIProviderFactory.SetDefaultProvider("ollama");
var villager = new GameObject("Tom");
var brain2 = villager.AddComponent<AIBrain>();
```

---

## 📊 AI System Architecture
 (GPT-4, cloud)
├── AnthropicProvider (Claude, cloud)
├── OllamaProvider (Llama/Mistral, local) ⭐
└── MockAIProvider (testing)
├── IAIProvider (interface)
├── OpenAIProvider
├── AnthropicProvider
└── MockAIProvider

AI Components
├── AIBrain (decision making)
├── DialogueSystem (conversations)
├── AIMemory (context retention)
└── AINpc (complete AI entity)

Behavior System
├── BehaviorTree
├── BehaviorNode (base)
├── SelectorNode
├── SequenceNode
├── ConditionNode
├── ActionNode
└── AIDecisionNode (LLM-powered)

Content Generation
└── AIContentGenerator
    ├── Character backstories
    ├── Quests
    ├── Items
    ├── Locations
    ├── Enemies
    ├── Dialogue
    └── Puzzles

Factories
└── AIFactory
    ├── CreateNPC
    ├── CreateVillager
    ├── CreateMerchant
    ├── CreateGuard
    ├── CreateQuestGiver
    ├── CreateCompanion
    └── CreateAIEnemy
```

---

## 🚨 Error Handling

```csharp
try
{
    var response = await npc.InteractAsync("Hello");
}
catch (HttpRequestException ex)
{
    Console.WriteLine($"Network error: {ex.Message}");
    // Fall back to default dialogue
    response = "I'm having trouble speaking right now.";
}
catch (Exception ex)
{
    Console.WriteLine($"AI error: {ex.Message}");
    // Log and continue
}
```

---

## 🎮 Complete Game Example

See `AI_EXAMPLES.md` for a complete working game with AI NPCs, dynamic quests, and adaptive difficulty!

---

**Your game engine is now AI-first! 🤖✨**

Create living, breathing worlds where NPCs think, remember, and evolve with AI and LLM integration built right into the core of your game engine!
