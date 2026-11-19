# Example: Using Ollama for Local AI NPCs

A complete working example showing how to use **free, local AI** with Ollama!

---

## Complete Game with Local AI

```csharp
using Microsoft.Xna.Framework;
using Mono3DGameEngine;
using Mono3DGameEngine.AI;
using Mono3DGameEngine.Scene;
using System;
using System.Threading.Tasks;

namespace MyGame
{
    public class Game1 : Game
    {
        private SceneManager sceneManager;

        public Game1()
        {
            IsMouseVisible = true;
        }

        protected override void Initialize()
        {
            base.Initialize();

            // Setup Ollama - FREE local AI! (No API keys needed)
            // Make sure you ran: ollama pull llama2
            AIProviderFactory.CreateOllamaProvider("llama2");

            // Load game scene
            sceneManager = new SceneManager();
            var villageScene = new VillageScene();
            sceneManager.RegisterScene("Village", villageScene);
            sceneManager.LoadScene("Village");
            villageScene.Initialize();
        }

        protected override void Update(GameTime gameTime)
        {
            sceneManager.Update(gameTime);
            base.Update(gameTime);
        }

        protected override void Draw(GameTime gameTime)
        {
            GraphicsDevice.Clear(Color.CornflowerBlue);
            sceneManager.Draw(gameTime);
            base.Draw(gameTime);
        }
    }

    public class VillageScene : Scene
    {
        private AINpc blacksmith;
        private AINpc merchant;
        private AINpc guard;
        private bool hasInteracted = false;

        public override void Initialize()
        {
            Console.WriteLine("=== AI Village Initializing ===");
            Console.WriteLine("Using Ollama for local, free AI!");
            Console.WriteLine();

            // Create camera
            var camera = new GameObject("Camera");
            camera.Transform.Position = new Vector3(0, 5, 15);
            camera.AddComponent<Camera>();
            AddGameObject(camera);

            // Create AI NPCs with Ollama (free local AI!)
            CreateNPCs();

            // Start interactions
            _ = SimulateGameplay();

            base.Initialize();
        }

        private void CreateNPCs()
        {
            Console.WriteLine("Creating AI NPCs...");

            // Blacksmith
            var blacksmithObj = AIFactory.CreateVillager("Brorn");
            blacksmithObj.Transform.Position = new Vector3(-5, 0, 0);
            blacksmith = blacksmithObj.GetComponent<AINpc>();
            blacksmith.Role = "blacksmith";
            blacksmith.Personality = "gruff but skilled craftsman";
            blacksmith.Brain.Learn("I forge weapons and armor");
            blacksmith.Brain.Learn("I've been smithing for 30 years");
            blacksmith.Brain.Learn("The quality of my work is unmatched");
            AddGameObject(blacksmithObj);
            Console.WriteLine("✓ Created Brorn the Blacksmith");

            // Merchant
            var merchantObj = AIFactory.CreateMerchant("Marcus");
            merchantObj.Transform.Position = new Vector3(5, 0, 0);
            merchant = merchantObj.GetComponent<AINpc>();
            merchant.Personality = "shrewd and business-minded";
            merchant.Brain.Learn("I sell rare goods from far lands");
            merchant.Brain.Learn("I always drive a hard bargain");
            AddGameObject(merchantObj);
            Console.WriteLine("✓ Created Marcus the Merchant");

            // Guard
            var guardObj = AIFactory.CreateGuard("Captain Stone");
            guardObj.Transform.Position = new Vector3(0, 0, -5);
            guard = guardObj.GetComponent<AINpc>();
            guard.Brain.Learn("I protect the village from threats");
            guard.Brain.Learn("I patrol the perimeter daily");
            guard.Brain.Learn("Safety of citizens is my priority");
            AddGameObject(guardObj);
            Console.WriteLine("✓ Created Captain Stone");
            Console.WriteLine();
        }

        private async Task SimulateGameplay()
        {
            await Task.Delay(2000);

            // === Act 1: Morning in the Village ===
            Console.WriteLine("=== Morning in the Village ===");
            Console.WriteLine();

            var blacksmithGreeting = await blacksmith.Dialogue.SayAsync("morning has arrived at the forge");
            Console.WriteLine($"🔨 Brorn: {blacksmithGreeting}");
            await Task.Delay(1500);

            var merchantGreeting = await merchant.Dialogue.SayAsync("opening shop for the day");
            Console.WriteLine($"💰 Marcus: {merchantGreeting}");
            await Task.Delay(1500);

            var guardGreeting = await guard.Dialogue.SayAsync("starting morning patrol");
            Console.WriteLine($"🛡️ Captain Stone: {guardGreeting}");
            Console.WriteLine();

            await Task.Delay(3000);

            // === Act 2: Player Visits Blacksmith ===
            Console.WriteLine("=== Player Visits the Blacksmith ===");
            Console.WriteLine();

            var response1 = await blacksmith.InteractAsync("Hello! I need a sword for my journey.");
            Console.WriteLine($"🧑 Player: Hello! I need a sword for my journey.");
            Console.WriteLine($"🔨 Brorn: {response1}");
            await Task.Delay(2000);

            var response2 = await blacksmith.Dialogue.SpeakAsync("How much for your best sword?");
            Console.WriteLine($"🧑 Player: How much for your best sword?");
            Console.WriteLine($"🔨 Brorn: {response2}");
            await Task.Delay(2000);

            // Blacksmith remembers the interaction
            blacksmith.Memory.RememberInteraction("Player", "Inquired about buying a sword", 0.7f);
            Console.WriteLine($"📝 [Brorn remembers this interaction]");
            Console.WriteLine();

            await Task.Delay(3000);

            // === Act 3: A Stranger Arrives ===
            Console.WriteLine("=== A Mysterious Stranger Arrives ===");
            Console.WriteLine();

            var strangerEvent = "A hooded stranger enters the village, looking suspicious";
            
            // All NPCs observe the event
            blacksmith.Observe(strangerEvent);
            merchant.Observe(strangerEvent);
            guard.Observe(strangerEvent);

            Console.WriteLine($"📢 Event: {strangerEvent}");
            Console.WriteLine();

            // NPCs react based on their personality
            var guardReaction = await guard.ReactToAsync(strangerEvent);
            Console.WriteLine($"🛡️ Captain Stone: {guardReaction}");
            await Task.Delay(1500);

            var blacksmithReaction = await blacksmith.ReactToAsync(strangerEvent);
            Console.WriteLine($"🔨 Brorn: {blacksmithReaction}");
            await Task.Delay(1500);

            var merchantReaction = await merchant.ReactToAsync(strangerEvent);
            Console.WriteLine($"💰 Marcus: {merchantReaction}");
            Console.WriteLine();

            await Task.Delay(3000);

            // === Act 4: Village Under Threat ===
            Console.WriteLine("=== Dragon Sighted! ===");
            Console.WriteLine();

            var dragonEvent = "A dragon has been spotted circling above the village!";
            Console.WriteLine($"🚨 ALERT: {dragonEvent}");
            Console.WriteLine();

            // All NPCs observe and react
            blacksmith.Observe(dragonEvent);
            merchant.Observe(dragonEvent);
            guard.Observe(dragonEvent);

            // Get all reactions simultaneously
            var reactions = await Task.WhenAll(
                blacksmith.ReactToAsync(dragonEvent),
                merchant.ReactToAsync(dragonEvent),
                guard.ReactToAsync(dragonEvent)
            );

            Console.WriteLine($"🔨 Brorn: {reactions[0]}");
            await Task.Delay(1000);
            Console.WriteLine($"💰 Marcus: {reactions[1]}");
            await Task.Delay(1000);
            Console.WriteLine($"🛡️ Captain Stone: {reactions[2]}");
            Console.WriteLine();

            await Task.Delay(2000);

            // === Act 5: Memory Check ===
            Console.WriteLine("=== NPC Memory Summary ===");
            Console.WriteLine();

            Console.WriteLine($"🔨 Brorn's Memories: {blacksmith.Memory.MemoryCount}");
            var brornMemories = blacksmith.Memory.RecallRecent(3);
            foreach (var memory in brornMemories)
                Console.WriteLine($"   - {memory.Content} (Importance: {memory.Importance:F2})");
            Console.WriteLine();

            Console.WriteLine($"🛡️ Captain Stone's Memories: {guard.Memory.MemoryCount}");
            var guardMemories = guard.Memory.RecallRecent(3);
            foreach (var memory in guardMemories)
                Console.WriteLine($"   - {memory.Content} (Importance: {memory.Importance:F2})");
            Console.WriteLine();

            // === Act 6: Generate a Quest ===
            Console.WriteLine("=== AI-Generated Quest ===");
            Console.WriteLine();

            var generator = new AIContentGenerator();
            var quest = await generator.GenerateQuestAsync("slay the dragon", DifficultyLevel.Hard);

            Console.WriteLine($"📜 Quest: {quest.Title}");
            Console.WriteLine($"📝 {quest.Description}");
            Console.WriteLine($"🎯 Objectives:");
            foreach (var obj in quest.Objectives)
                Console.WriteLine($"   - {obj}");
            Console.WriteLine($"🏆 Reward: {quest.Reward}");
            Console.WriteLine();

            Console.WriteLine("=== Demo Complete! ===");
            Console.WriteLine("All NPCs are powered by Ollama running locally on your machine!");
            Console.WriteLine("No API keys, no cloud, no cost! 🦙✨");
        }

        public override void Update(GameTime gameTime)
        {
            // NPCs think and update automatically
            base.Update(gameTime);
        }
    }
}
```

---

## Running This Example

### Step 1: Install Ollama

```bash
# macOS/Linux
curl -fsSL https://ollama.ai/install.sh | sh

# Or download for Windows from: https://ollama.ai
```

### Step 2: Download a Model

```bash
# Start Ollama server
ollama serve

# In another terminal, download Llama 2
ollama pull llama2

# Or try Mistral for better dialogue
ollama pull mistral
```

### Step 3: Run Your Game

```bash
dotnet run --project Mono3DGameEngine.Player/Mono3DGameEngine.Player.csproj
```

---

## Expected Output

```
=== AI Village Initializing ===
Using Ollama for local, free AI!

Creating AI NPCs...
✓ Created Brorn the Blacksmith
✓ Created Marcus the Merchant
✓ Created Captain Stone

=== Morning in the Village ===

🔨 Brorn: The forge fires are lit. Time to shape some steel.
💰 Marcus: Another day, another gold coin. My shop is open for business!
🛡️ Captain Stone: All quiet. Beginning my rounds to ensure the village is safe.

=== Player Visits the Blacksmith ===

🧑 Player: Hello! I need a sword for my journey.
🔨 Brorn: Aye, I can craft you a fine blade. What kind of journey? Combat or ceremonial?
🧑 Player: How much for your best sword?
🔨 Brorn: My finest work? That'll be 500 gold. Worth every coin, I guarantee it.
📝 [Brorn remembers this interaction]

=== A Mysterious Stranger Arrives ===

📢 Event: A hooded stranger enters the village, looking suspicious

🛡️ Captain Stone: I don't like the look of this. I'll keep a close watch on that one.
🔨 Brorn: Strangers don't bother me, but I'll keep my hammer close just in case.
💰 Marcus: A new customer, perhaps? Though they look like trouble...

=== Dragon Sighted! ===

🚨 ALERT: A dragon has been spotted circling above the village!

🔨 Brorn: Dragon scales make for excellent armor! I'll prepare my forge.
💰 Marcus: This is bad for business. Maybe I should close up shop...
🛡️ Captain Stone: Sound the alarm! Everyone to safety! I'll rally the guards!

=== NPC Memory Summary ===

🔨 Brorn's Memories: 5
   - Dragon sighting event (Importance: 1.00)
   - Stranger observation (Importance: 0.50)
   - Player interaction about sword (Importance: 0.70)

🛡️ Captain Stone's Memories: 4
   - Dragon threat detected (Importance: 1.00)
   - Suspicious stranger noted (Importance: 0.80)
   - Morning patrol started (Importance: 0.30)

=== AI-Generated Quest ===

📜 Quest: The Dragon's Bane
📝 A fearsome dragon threatens our village. Brave adventurers must seek out the beast in its mountain lair and put an end to its reign of terror.
🎯 Objectives:
   - Gather information about the dragon's lair location
   - Acquire dragon-slaying weapons and fire resistance potions
   - Journey to the Scorched Peaks
   - Confront and defeat the dragon
   - Return with proof of victory
🏆 Reward: 5000 gold, Dragon Slayer title, and the village's eternal gratitude

=== Demo Complete! ===
All NPCs are powered by Ollama running locally on your machine!
No API keys, no cloud, no cost! 🦙✨
```

---

## What's Happening Behind the Scenes

1. **Ollama Server** - Running locally on port 11434
2. **Llama 2 Model** - 7B parameter model loaded in RAM
3. **AI Requests** - Sent to local server (no internet needed!)
4. **NPCs Think** - Each NPC uses AI to generate responses
5. **Memory System** - NPCs remember events and interactions
6. **Quest Generation** - AI creates dynamic quest content

---

## Performance Notes

- **First Response**: ~2-5 seconds (model warm-up)
- **Subsequent Responses**: ~1-3 seconds
- **RAM Usage**: ~8GB for Llama 2 7B
- **No Internet Required**: Works completely offline!

---

## Try Different Models

```csharp
// Fast responses (2.7B model)
AIProviderFactory.CreateOllamaProvider("phi");

// Better quality dialogue (7B model)
AIProviderFactory.CreateOllamaProvider("mistral");

// Code-focused NPCs (7B model)
AIProviderFactory.CreateOllamaProvider("codellama");

// Smallest/fastest (1.1B model)
AIProviderFactory.CreateOllamaProvider("tinyllama");
```

---

**You now have a complete game with AI NPCs running 100% locally!** 🦙🎮✨

- ✅ No API keys
- ✅ No monthly costs
- ✅ No data sent to cloud
- ✅ Works offline
- ✅ Unlimited requests

See [OLLAMA_SETUP.md](OLLAMA_SETUP.md) for detailed Ollama configuration!
