# AI System Examples

Complete examples demonstrating the AI/LLM capabilities of Mono3D Game Engine.

---

## Example 1: Complete AI Village Scene

```csharp
using Microsoft.Xna.Framework;
using Mono3DGameEngine.Core;
using Mono3DGameEngine.AI;
using Mono3DGameEngine.AI.Components;
using System.Threading.Tasks;

public class AIVillageScene : Scene
{
    private AINpc blacksmith;
    private AINpc innkeeper;
    private AINpc guard;
    private AINpc questGiver;

    public override void Initialize()
    {
        // Setup AI provider - use Ollama for FREE local AI!
        AIProviderFactory.CreateOllamaProvider("llama2"); // Free, local, private!
        // Alternative: AIProviderFactory.CreateMockProvider(); // For testing
        
        // Create camera
        var camera = new GameObject("Camera");
        camera.Transform.Position = new Vector3(0, 5, 15);
        camera.AddComponent<Camera>();
        AddGameObject(camera);

        // Create village NPCs
        CreateVillageNPCs();
        
        // Simulate village life
        _ = SimulateVillageLife();

        base.Initialize();
    }

    private void CreateVillageNPCs()
    {
        // Blacksmith
        var blacksmithObj = AIFactory.CreateVillager("Brorn");
        blacksmithObj.Transform.Position = new Vector3(-5, 0, 0);
        blacksmith = blacksmithObj.GetComponent<AINpc>();
        blacksmith.Role = "blacksmith";
        blacksmith.Personality = "gruff but skilled";
        blacksmith.Brain.Learn("I forge the finest weapons");
        blacksmith.Brain.Learn("My family has been smithing for generations");
        AddGameObject(blacksmithObj);

        // Innkeeper
        var innkeeperObj = AIFactory.CreateVillager("Mira");
        innkeeperObj.Transform.Position = new Vector3(5, 0, 0);
        innkeeper = innkeeperObj.GetComponent<AINpc>();
        innkeeper.Role = "innkeeper";
        innkeeper.Personality = "warm and welcoming";
        innkeeper.Brain.Learn("I run the village inn");
        innkeeper.Brain.Learn("I know all the local gossip");
        AddGameObject(innkeeperObj);

        // Guard
        var guardObj = AIFactory.CreateGuard("Captain Stone");
        guardObj.Transform.Position = new Vector3(0, 0, -5);
        guard = guardObj.GetComponent<AINpc>();
        guard.Brain.Learn("I keep the village safe");
        guard.Brain.Learn("I patrol the perimeter");
        AddGameObject(guardObj);

        // Quest Giver
        var questObj = AIFactory.CreateQuestGiver("Old Sage");
        questObj.Transform.Position = new Vector3(0, 0, 5);
        questGiver = questObj.GetComponent<AINpc>();
        questGiver.Brain.Learn("I know ancient prophecies");
        AddGameObject(questObj);
    }

    private async Task SimulateVillageLife()
    {
        await Task.Delay(2000); // Wait for initialization

        // Morning: NPCs wake up and greet each other
        Console.WriteLine("=== Morning in the Village ===");
        
        var blacksmithGreeting = await blacksmith.Dialogue.SayAsync("morning has arrived");
        Console.WriteLine($"Brorn: {blacksmithGreeting}");

        var innkeeperGreeting = await innkeeper.Dialogue.SayAsync("starting the day");
        Console.WriteLine($"Mira: {innkeeperGreeting}");

        await Task.Delay(3000);

        // Event: A traveler arrives
        Console.WriteLine("\n=== A Traveler Arrives ===");
        
        var travellerEvent = "A mysterious traveler arrives at the village";
        blacksmith.Observe(travellerEvent);
        innkeeper.Observe(travellerEvent);
        guard.Observe(travellerEvent);

        var guardReaction = await guard.ReactToAsync(travellerEvent);
        Console.WriteLine($"Captain Stone: {guardReaction}");

        var innkeeperReaction = await innkeeper.ReactToAsync(travellerEvent);
        Console.WriteLine($"Mira: {innkeeperReaction}");

        await Task.Delay(3000);

        // Player interaction: Talk to quest giver
        Console.WriteLine("\n=== Player Seeks Quest ===");
        
        var questResponse = await questGiver.InteractAsync(
            "I seek adventure. Do you have any quests?"
        );
        Console.WriteLine($"Old Sage: {questResponse}");

        await Task.Delay(3000);

        // Event: Dragon sighting!
        Console.WriteLine("\n=== Dragon Sighted! ===");
        
        var dragonEvent = "A dragon has been spotted near the village";
        blacksmith.Observe(dragonEvent);
        innkeeper.Observe(dragonEvent);
        guard.Observe(dragonEvent);
        questGiver.Observe(dragonEvent);

        // Each NPC reacts according to their personality
        var reactions = await Task.WhenAll(
            blacksmith.ReactToAsync(dragonEvent),
            innkeeper.ReactToAsync(dragonEvent),
            guard.ReactToAsync(dragonEvent),
            questGiver.ReactToAsync(dragonEvent)
        );

        Console.WriteLine($"Brorn: {reactions[0]}");
        Console.WriteLine($"Mira: {reactions[1]}");
        Console.WriteLine($"Captain Stone: {reactions[2]}");
        Console.WriteLine($"Old Sage: {reactions[3]}");
    }

    public async Task PlayerTalksToBlacksmith()
    {
        Console.WriteLine("\n=== Player Visits Blacksmith ===");
        
        var response1 = await blacksmith.InteractAsync("Hello! Can you make me a sword?");
        Console.WriteLine($"Brorn: {response1}");

        var response2 = await blacksmith.Dialogue.SpeakAsync("How much would it cost?");
        Console.WriteLine($"Brorn: {response2}");

        var response3 = await blacksmith.Dialogue.SpeakAsync("I'll take it!");
        Console.WriteLine($"Brorn: {response3}");

        // Blacksmith remembers the transaction
        blacksmith.Memory.RememberInteraction("Player", "Bought a sword", 0.7f);
    }
}
```

---

## Example 2: Dynamic Quest System

```csharp
using Mono3DGameEngine.AI.ContentGeneration;
using System.Threading.Tasks;

public class DynamicQuestSystem
{
    private AIContentGenerator generator;
    private List<Quest> activeQuests = new List<Quest>();

    public DynamicQuestSystem()
    {
        generator = new AIContentGenerator();
    }

    public async Task<Quest> GenerateDailyQuest()
    {
        var themes = new[] { 
            "dragon slaying", 
            "artifact recovery", 
            "rescue mission",
            "mystery investigation",
            "dungeon exploration"
        };
        
        var theme = themes[Random.Shared.Next(themes.Length)];
        var difficulty = (DifficultyLevel)Random.Shared.Next(4);

        Console.WriteLine($"Generating {difficulty} quest: {theme}...");
        
        var quest = await generator.GenerateQuestAsync(theme, difficulty);
        activeQuests.Add(quest);

        Console.WriteLine($"\n=== New Quest Available ===");
        Console.WriteLine($"Title: {quest.Title}");
        Console.WriteLine($"Description: {quest.Description}");
        Console.WriteLine($"Objectives:");
        foreach (var obj in quest.Objectives)
            Console.WriteLine($"  - {obj}");
        Console.WriteLine($"Reward: {quest.Reward}");

        return quest;
    }

    public async Task GenerateQuestChain()
    {
        Console.WriteLine("=== Generating Quest Chain ===\n");

        // Chapter 1
        var quest1 = await generator.GenerateQuestAsync("investigate disappearances", DifficultyLevel.Easy);
        Console.WriteLine($"Chapter 1: {quest1.Title}");

        // Chapter 2 (based on Chapter 1)
        var quest2 = await generator.GenerateQuestAsync("confront the cult", DifficultyLevel.Medium);
        Console.WriteLine($"Chapter 2: {quest2.Title}");

        // Chapter 3 (finale)
        var quest3 = await generator.GenerateQuestAsync("stop the ritual", DifficultyLevel.Hard);
        Console.WriteLine($"Chapter 3: {quest3.Title}");
    }
}
```

---

## Example 3: Adaptive Companion AI

```csharp
using Microsoft.Xna.Framework;
using Mono3DGameEngine.Core;
using Mono3DGameEngine.AI.Components;

public class AdaptiveCompanion : Component
{
    private AINpc companion;
    private float playerHealth = 100f;
    private float companionLoyalty = 50f;
    private int battlesFought = 0;

    public override void Initialize()
    {
        base.Initialize();

        // Create companion
        var companionObj = AIFactory.CreateCompanion("Luna");
        companion = companionObj.GetComponent<AINpc>();
        
        companion.Personality = "loyal and protective, but cautious";
        companion.Brain.ThinkInterval = 2f; // Think every 2 seconds

        // Subscribe to events
        companion.Brain.OnDecision += OnCompanionDecision;
        companion.Memory.OnMemoryCreated += OnCompanionMemory;
    }

    public override void Update(GameTime gameTime)
    {
        // Companion monitors player
        MonitorPlayer();
        
        // Companion makes autonomous decisions
        _ = MakeCompanionDecisions();
    }

    private void MonitorPlayer()
    {
        // Check player health
        if (playerHealth < 30f && !companion.Memory.SearchMemories("player is wounded").Any())
        {
            companion.Observe("Player is badly wounded!");
        }

        // Update loyalty based on actions
        if (battlesFought > 10)
        {
            companionLoyalty = Math.Min(100f, companionLoyalty + 10f);
            companion.Brain.Learn("We have fought many battles together");
        }
    }

    private async Task MakeCompanionDecisions()
    {
        // Companion decides whether to heal, attack, or retreat
        var context = $"Player health: {playerHealth}, " +
                     $"Loyalty: {companionLoyalty}, " +
                     $"Battles: {battlesFought}";

        var decision = await companion.DecideActionAsync(context);
        
        if (decision != null)
        {
            ProcessCompanionDecision(decision);
        }
    }

    private void OnCompanionDecision(string decision)
    {
        Console.WriteLine($"Luna thinks: {decision}");
        
        // Companion becomes more confident with experience
        if (battlesFought > 20)
        {
            companion.Brain.Personality = "loyal, protective, and confident";
        }
    }

    private void OnCompanionMemory(MemoryEntry memory)
    {
        // Companion shares important memories
        if (memory.Importance > 0.8f)
        {
            _ = companion.Dialogue.SayAsync($"I remember: {memory.Content}");
        }
    }

    private void ProcessCompanionDecision(string decision)
    {
        decision = decision.ToLower();
        
        if (decision.Contains("heal"))
        {
            playerHealth = Math.Min(100f, playerHealth + 30f);
            Console.WriteLine("Luna casts healing spell!");
        }
        else if (decision.Contains("attack"))
        {
            Console.WriteLine("Luna attacks the enemy!");
            battlesFought++;
        }
        else if (decision.Contains("retreat") || decision.Contains("flee"))
        {
            Console.WriteLine("Luna suggests retreating!");
        }
    }

    public async Task TalkToCompanion(string message)
    {
        var response = await companion.InteractAsync(message);
        Console.WriteLine($"Luna: {response}");
        
        // Loyalty changes based on conversation
        if (message.ToLower().Contains("thank"))
            companionLoyalty += 5f;
    }
}
```

---

## Example 4: Procedural Dungeon with AI

```csharp
using Mono3DGameEngine.AI.ContentGeneration;

public class ProceduralDungeon
{
    private AIContentGenerator generator;

    public ProceduralDungeon()
    {
        generator = new AIContentGenerator();
    }

    public async Task GenerateDungeon(string theme)
    {
        Console.WriteLine($"=== Generating {theme} Dungeon ===\n");

        // Generate dungeon description
        var description = await generator.GenerateLocationDescriptionAsync(
            $"{theme} Dungeon",
            "ancient dungeon"
        );
        Console.WriteLine($"Description: {description}\n");

        // Generate rooms
        await GenerateRoom("entrance hall", theme);
        await GenerateRoom("treasure chamber", theme);
        await GenerateRoom("boss arena", theme);

        // Generate enemies for each level
        Console.WriteLine("\n=== Dungeon Enemies ===");
        var enemy1 = await generator.GenerateEnemyAsync($"{theme} minion", 5);
        var enemy2 = await generator.GenerateEnemyAsync($"{theme} elite", 10);
        var enemy3 = await generator.GenerateEnemyAsync($"{theme} boss", 20);

        DisplayEnemy(enemy1);
        DisplayEnemy(enemy2);
        DisplayEnemy(enemy3);

        // Generate loot
        Console.WriteLine("\n=== Dungeon Loot ===");
        var weapon = await generator.GenerateItemDescriptionAsync(
            $"{theme} Blade",
            "legendary weapon"
        );
        Console.WriteLine($"Weapon: {weapon}");

        var armor = await generator.GenerateItemDescriptionAsync(
            $"{theme} Armor",
            "enchanted armor"
        );
        Console.WriteLine($"Armor: {armor}");

        // Generate puzzle
        Console.WriteLine("\n=== Dungeon Puzzle ===");
        var puzzle = await generator.GeneratePuzzleAsync($"{theme} ancient lock");
        Console.WriteLine($"Puzzle: {puzzle.Question}");
        Console.WriteLine($"Hints: {string.Join(", ", puzzle.Hints)}");
    }

    private async Task GenerateRoom(string roomName, string theme)
    {
        var description = await generator.GenerateLocationDescriptionAsync(
            roomName,
            $"{theme} chamber"
        );
        Console.WriteLine($"[{roomName}]: {description}");
    }

    private void DisplayEnemy(EnemyData enemy)
    {
        Console.WriteLine($"\n{enemy.Name}");
        Console.WriteLine($"  HP: {enemy.Health} | ATK: {enemy.Attack} | DEF: {enemy.Defense}");
        Console.WriteLine($"  {enemy.Description}");
        Console.WriteLine($"  Special: {enemy.SpecialAbility}");
    }
}
```

---

## Example 5: Living World Events

```csharp
public class LivingWorldSystem : Component
{
    private List<AINpc> worldNPCs = new List<AINpc>();
    private AIContentGenerator generator;
    private float eventTimer = 0f;
    private float eventInterval = 60f; // Event every 60 seconds

    public override void Initialize()
    {
        base.Initialize();
        generator = new AIContentGenerator();
        
        // Register all NPCs in the world
        RegisterWorldNPCs();
    }

    public override void Update(GameTime gameTime)
    {
        eventTimer += (float)gameTime.ElapsedGameTime.TotalSeconds;
        
        if (eventTimer >= eventInterval)
        {
            eventTimer = 0f;
            _ = TriggerRandomWorldEvent();
        }
    }

    private void RegisterWorldNPCs()
    {
        // Find all AINpc components in the scene
        var allObjects = GameObject.Scene.GetAllGameObjects();
        foreach (var obj in allObjects)
        {
            var npc = obj.GetComponent<AINpc>();
            if (npc != null)
                worldNPCs.Add(npc);
        }
    }

    private async Task TriggerRandomWorldEvent()
    {
        var events = new[]
        {
            "A shooting star crosses the night sky",
            "Distant thunder rumbles",
            "A merchant caravan arrives",
            "Strange lights appear in the forest",
            "A traveler asks for directions",
            "Rain begins to fall",
            "A festival starts in the town square"
        };

        var worldEvent = events[Random.Shared.Next(events.Length)];
        Console.WriteLine($"\n=== World Event: {worldEvent} ===");

        // All NPCs observe the event
        foreach (var npc in worldNPCs)
        {
            npc.Observe(worldEvent);
            
            // Some NPCs react
            if (Random.Shared.NextDouble() > 0.5)
            {
                var reaction = await npc.ReactToAsync(worldEvent);
                if (!string.IsNullOrEmpty(reaction))
                    Console.WriteLine($"{npc.Name}: {reaction}");
            }
        }
    }

    public async Task CreateWorldCrisis()
    {
        Console.WriteLine("\n=== WORLD CRISIS ===");
        
        var crisis = "An ancient evil awakens in the mountains";
        
        // Generate quest to deal with crisis
        var emergencyQuest = await generator.GenerateQuestAsync(
            "stop the ancient evil",
            DifficultyLevel.Expert
        );

        Console.WriteLine($"Emergency Quest: {emergencyQuest.Title}");
        Console.WriteLine(emergencyQuest.Description);

        // All NPCs react to crisis
        foreach (var npc in worldNPCs)
        {
            npc.Observe(crisis);
            npc.Memory.Remember(crisis, MemoryType.Event, 1.0f); // Max importance
            
            var reaction = await npc.ReactToAsync(crisis);
            Console.WriteLine($"{npc.Name}: {reaction}");
        }
    }
}
```

---

## Example 6: AI-Driven Combat Tactics

```csharp
using Mono3DGameEngine.AI.Behaviors;

public class TacticalAI : Component
{
    private BehaviorTree behaviorTree;
    private AINpc npc;
    private float playerDistance;
    private float health = 100f;

    public override void Initialize()
    {
        base.Initialize();

        npc = GameObject.GetComponent<AINpc>();
        
        // Build tactical behavior tree
        var root = new SelectorNode(
            // Flee if low health
            new SequenceNode(
                new ConditionNode(tree => health < 30f),
                new ActionNode(tree => {
                    Console.WriteLine($"{npc.Name} flees!");
                    return NodeStatus.Success;
                })
            ),
            
            // Call for help if surrounded
            new SequenceNode(
                new ConditionNode(tree => tree.GetValue<int>("enemyCount") > 3),
                new AIDecisionNode("Should I call for reinforcements?", null),
                new ActionNode(tree => {
                    Console.WriteLine($"{npc.Name} calls for backup!");
                    return NodeStatus.Success;
                })
            ),
            
            // Use special ability if available
            new SequenceNode(
                new ConditionNode(tree => tree.GetValue<bool>("abilityReady")),
                new ConditionNode(tree => playerDistance < 10f),
                new ActionNode(tree => {
                    Console.WriteLine($"{npc.Name} uses special ability!");
                    tree.SetValue("abilityReady", false);
                    return NodeStatus.Success;
                })
            ),
            
            // Attack if in range
            new SequenceNode(
                new ConditionNode(tree => playerDistance < 5f),
                new ActionNode(tree => {
                    Console.WriteLine($"{npc.Name} attacks!");
                    return NodeStatus.Success;
                })
            ),
            
            // Chase player
            new ActionNode(tree => {
                Console.WriteLine($"{npc.Name} moves toward player");
                return NodeStatus.Running;
            })
        );

        behaviorTree = GameObject.AddComponent<BehaviorTree>(root);
        behaviorTree.Start();
    }

    public override void Update(GameTime gameTime)
    {
        // Update blackboard values
        behaviorTree.SetValue("playerDistance", playerDistance);
        behaviorTree.SetValue("enemyCount", 2); // Example
        behaviorTree.SetValue("abilityReady", true); // Example

        // Behavior tree updates automatically
    }

    public void TakeDamage(float damage)
    {
        health -= damage;
        npc.Memory.RememberEmotion("anger", "I was attacked!", 0.8f);
    }
}
```

---

## Running the Examples

```csharp
public class Game1 : Game
{
    protected override async void Initialize()
    {
        base.Initialize();

        // Setup AI
        AIProviderFactory.CreateMockProvider();

        // Load AI Village Scene
        var scene = new AIVillageScene();
        sceneManager.LoadScene(scene);

        // Or try other examples:
        // var questSystem = new DynamicQuestSystem();
        // await questSystem.GenerateDailyQuest();

        // var dungeon = new ProceduralDungeon();
        // await dungeon.GenerateDungeon("cursed");
    }
}
```

---

**These examples demonstrate the full power of AI-first game development!** 🤖🎮✨
