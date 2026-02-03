# 🤖 AI/LLM Integration - Quick Reference

## 🚀 5-Minute Start Guide

### 1. Setup (Choose One)

```csharp
// Best: Ollama (FREE, local, private!) ⭐ RECOMMENDED
AIProviderFactory.CreateOllamaProvider("llama2");
// See OLLAMA_SETUP.md for 5-minute installation

// For production with OpenAI (paid)
AIProviderFactory.CreateOpenAIProvider("sk-...", "gpt-4");

// For production with Claude (paid)
AIProviderFactory.CreateAnthropicProvider("sk-ant-...", "claude-3-5-sonnet-20241022");

// For testing/development (mock responses)
AIProviderFactory.CreateMockProvider();
```

### 2. Create AI NPC (One Line!)

```csharp
var npc = AIFactory.CreateVillager("Tom");
sceneManager.CurrentScene.AddGameObject(npc);
```

### 3. Interact

```csharp
var aiNpc = npc.GetComponent<AINpc>();
string response = await aiNpc.InteractAsync("Hello!");
Console.WriteLine($"Tom: {response}");
```

**That's it! Your NPC now has AI, memory, and personality!** ✨

---

## 📦 What's Included

### AI Components (Add to GameObjects)

| Component | Purpose | Use When |
|-----------|---------|----------|
| `AIBrain` | Decision making | NPC needs to think/decide |
| `DialogueSystem` | Conversations | NPC talks with player |
| `AIMemory` | Remember events | NPC needs context/history |
| `AINpc` | All-in-one | Want complete AI character |
| `BehaviorTree` | Complex behaviors | Need structured AI logic |

### AI Providers (Backend Services)

| Provider | Model | Use For |
|----------|-------|---------|
| `OllamaProvider` ⭐ | Llama/Mistral/Phi | **FREE, local, private!** |
| `OpenAIProvider` | GPT-4, GPT-3.5 | Production, highest quality |
| `AnthropicProvider` | Claude 3.5 | Production, nuanced responses |
| `MockAIProvider` | Simulated | Testing, no setup needed |

### Content Generators

| Method | Returns | Example |
|--------|---------|---------|
| `GenerateCharacterBackstoryAsync` | string | Character history |
| `GenerateQuestAsync` | Quest | Dynamic missions |
| `GenerateItemDescriptionAsync` | string | Item lore |
| `GenerateLocationDescriptionAsync` | string | Area flavor text |
| `GenerateEnemyAsync` | EnemyData | Complete enemy stats |
| `GenerateDialogueLinesAsync` | string[] | Response options |
| `GeneratePuzzleAsync` | Puzzle | Riddles/challenges |

### NPC Factory Types

```csharp
AIFactory.CreateVillager("Tom")      // Friendly helper
AIFactory.CreateMerchant("Marcus")   // Trader
AIFactory.CreateGuard("Stone")       // Protector
AIFactory.CreateQuestGiver("Sage")   // Quest provider
AIFactory.CreateCompanion("Luna")    // Follower
AIFactory.CreateAIEnemy("Goblin", "goblin") // Hostile
```

---

## 💡 Common Patterns

### Pattern 1: Simple Dialogue

```csharp
var npc = AIFactory.CreateVillager("Anna");
var ai = npc.GetComponent<AINpc>();

// Single interaction
string response = await ai.InteractAsync("What's your story?");

// Multi-turn conversation
ai.Dialogue.StartConversation("rumors");
string r1 = await ai.Dialogue.SpeakAsync("Any news?");
string r2 = await ai.Dialogue.SpeakAsync("Tell me more!");
ai.Dialogue.EndConversation();
```

### Pattern 2: Learning NPC

```csharp
var npc = AIFactory.CreateGuard("Marcus");
var ai = npc.GetComponent<AINpc>();

// Teach the NPC
ai.Brain.Learn("I protect the castle");
ai.Brain.Learn("The king is kind but firm");

// NPC uses learned knowledge in conversations
string response = await ai.InteractAsync("Tell me about the king");
// Response will reference learned facts!
```

### Pattern 3: Memory & Context

```csharp
var npc = AIFactory.CreateMerchant("Raj");
var ai = npc.GetComponent<AINpc>();

// NPC observes world
ai.Observe("Player bought a sword");
ai.Memory.RememberInteraction("Player", "Purchased weapon", 0.8f);

// Later...
ai.Memory.SearchMemories("sword"); // Find past interactions
var recent = ai.Memory.RecallRecent(5); // Last 5 memories
```

### Pattern 4: Dynamic Quest Generation

```csharp
var generator = new AIContentGenerator();

// Generate quest
var quest = await generator.GenerateQuestAsync(
    "rescue the princess",
    DifficultyLevel.Hard
);

// Use quest data
Console.WriteLine($"Quest: {quest.Title}");
foreach (var objective in quest.Objectives)
    Console.WriteLine($"- {objective}");
Console.WriteLine($"Reward: {quest.Reward}");
```

### Pattern 5: Procedural Enemy

```csharp
var generator = new AIContentGenerator();

// Generate enemy for current level
int playerLevel = 15;
var enemy = await generator.GenerateEnemyAsync("dragon", playerLevel);

// Create game object with stats
var dragonObj = new GameObject(enemy.Name);
var character = dragonObj.AddComponent<Character>();
character.Health = enemy.Health;
// ... use other stats
```

### Pattern 6: Behavior Tree with AI

```csharp
using Mono3DGameEngine.AI.Behaviors;

var tree = new SelectorNode(
    // Try AI decision first
    new AIDecisionNode("Should I attack or flee?", provider),
    
    // Fall back to traditional behavior
    new SequenceNode(
        new ConditionNode(tree => tree.GetValue<bool>("lowHealth")),
        new ActionNode(tree => { Flee(); return NodeStatus.Success; })
    )
);

var npc = new GameObject("SmartEnemy");
var behaviorTree = npc.AddComponent<BehaviorTree>();
behaviorTree.SetRoot(tree);
behaviorTree.Start();
```

---

## ⚙️ Configuration Tips

### Temperature Settings

```csharp
var options = new AIRequestOptions
{
    Temperature = 0.3f,  // More consistent, predictable
    Temperature = 0.7f,  // Balanced (default)
    Temperature = 0.9f,  // More creative, varied
};
```

### Memory Management

```csharp
var memory = npc.GetComponent<AIMemory>();
memory.MaxMemories = 100;     // Keep last 100 memories
memory.ForgetThreshold = 0.1f; // Forget below 0.1 importance
```

### Think Frequency

```csharp
var brain = npc.GetComponent<AIBrain>();
brain.ThinkInterval = 2.0f; // Think every 2 seconds
```

---

## 🎯 Best Practices

### ✅ DO
- Use mock provider for development/testing
- Cache frequently used AI responses
- Rate limit AI calls (use ThinkInterval)
- Provide specific context in prompts
- Handle async properly with await
- Let NPCs learn and remember

### ❌ DON'T
- Block game thread with `.Result` or `.Wait()`
- Make AI calls every frame
- Use vague prompts ("do something")
- Ignore error handling
- Create duplicate NPCs with same AI
- Forget to set personality/goals

---

## 🐛 Troubleshooting

### "No AI provider set"
```csharp
// Solution: Initialize provider before use
AIProviderFactory.CreateMockProvider(); // or OpenAI/Anthropic
```

### "API rate limit exceeded"
```csharp
// Solution: Increase ThinkInterval
brain.ThinkInterval = 5.0f; // Slower thinking
```

### "NPC responses are generic"
```csharp
// Solution: Add personality and knowledge
npc.Brain.Personality = "grumpy old wizard";
npc.Brain.Learn("I lived through the great war");
npc.Brain.Learn("I don't trust strangers");
```

### "Memory growing too large"
```csharp
// Solution: Configure memory limits
memory.MaxMemories = 50;
memory.ForgetThreshold = 0.2f;
```

---

## 📚 Full Documentation

- **[AI Integration Guide](AI_INTEGRATION_GUIDE.md)** - Complete reference
- **[AI Examples](AI_EXAMPLES.md)** - Working code examples
- **[AI System Overview](AI_SYSTEM_OVERVIEW.md)** - Architecture details

---

## 🎮 Example Game Scenarios

### RPG Village
```csharp
var blacksmith = AIFactory.CreateVillager("Brorn");
blacksmith.GetComponent<AINpc>().Role = "blacksmith";

var innkeeper = AIFactory.CreateVillager("Mira");
innkeeper.GetComponent<AINpc>().Role = "innkeeper";

var guard = AIFactory.CreateGuard("Captain");
```

### Quest System
```csharp
var questGiver = AIFactory.CreateQuestGiver("Oracle");
var generator = new AIContentGenerator();
var quest = await generator.GenerateQuestAsync("ancient evil", DifficultyLevel.Hard);
```

### Companion System
```csharp
var companion = AIFactory.CreateCompanion("Luna");
var ai = companion.GetComponent<AINpc>();

// Companion learns about player
ai.Brain.Learn("My friend is brave");
ai.Memory.RememberInteraction("Player", "Saved me from wolves", 1.0f);
```

### Dynamic Dungeon
```csharp
var generator = new AIContentGenerator();

// Generate everything with AI
var dungeon = await generator.GenerateLocationDescriptionAsync("Dark Temple", "ruins");
var boss = await generator.GenerateEnemyAsync("demon lord", 50);
var puzzle = await generator.GeneratePuzzleAsync("ancient lock");
var loot = await generator.GenerateItemDescriptionAsync("Legendary Sword", "weapon");
```

---

**Your game now has AI superpowers! 🤖✨**

Start with the simple patterns above, then explore the full documentation for advanced features!
