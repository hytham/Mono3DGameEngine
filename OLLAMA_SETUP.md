# 🦙 Ollama Setup Guide

Run powerful AI models **locally on your computer** - completely free, private, and offline!

---

## 🚀 Quick Start (5 Minutes)

### Step 1: Install Ollama

**Windows:**
```bash
# Download from: https://ollama.ai/download
# Run the installer
```

**macOS:**
```bash
brew install ollama
```

**Linux:**
```bash
curl -fsSL https://ollama.ai/install.sh | sh
```

### Step 2: Start Ollama Server

```bash
ollama serve
```

Leave this terminal running in the background.

### Step 3: Pull a Model

Open a new terminal and download a model:

```bash
# Recommended for gaming (fast, good quality)
ollama pull llama2

# Or try other models:
ollama pull mistral      # Great for dialogue
ollama pull phi          # Smallest, fastest
ollama pull codellama    # Good for technical NPCs
ollama pull gemma        # Google's model
```

### Step 4: Use in Your Game!

```csharp
using Mono3DGameEngine.AI;

// That's it! Just one line to use local AI
AIProviderFactory.CreateOllamaProvider("llama2");

// Now create AI NPCs
var npc = AIFactory.CreateVillager("Tom");
var response = await npc.GetComponent<AINpc>().InteractAsync("Hello!");
```

**No API keys, no cloud, no cost!** 🎉

---

## 🎮 Recommended Models for Games

### For NPCs & Dialogue (Best Quality)
```bash
ollama pull llama2           # 7B - Good balance
ollama pull mistral          # 7B - Excellent dialogue
ollama pull llama2:13b       # 13B - Better but slower
```

### For Fast Performance (Best Speed)
```bash
ollama pull phi              # 2.7B - Very fast!
ollama pull tinyllama        # 1.1B - Ultra fast!
```

### For Technical/Code NPCs
```bash
ollama pull codellama        # Great for tech dialogue
ollama pull deepseek-coder   # Code-focused
```

### For Storytelling
```bash
ollama pull neural-chat      # Fine-tuned for chat
ollama pull openchat         # Optimized dialogue
```

---

## 💻 System Requirements

| Model Size | RAM Needed | Speed | Quality |
|------------|------------|-------|---------|
| 1B-3B (phi, tinyllama) | 4GB | ⚡⚡⚡ | ⭐⭐ |
| 7B (llama2, mistral) | 8GB | ⚡⚡ | ⭐⭐⭐ |
| 13B | 16GB | ⚡ | ⭐⭐⭐⭐ |
| 70B+ | 32GB+ | 🐌 | ⭐⭐⭐⭐⭐ |

**Recommendation for games:** Use 7B models (llama2 or mistral) on systems with 8GB+ RAM.

---

## 🎯 Usage Examples

### Basic Setup

```csharp
// Use default model (llama2)
AIProviderFactory.CreateOllamaProvider();

// Use specific model
AIProviderFactory.CreateOllamaProvider("mistral");

// Use custom Ollama server (if not on localhost)
AIProviderFactory.CreateOllamaProvider("llama2", "http://192.168.1.100:11434");
```

### Check Available Models

```csharp
var provider = AIProviderFactory.CreateOllamaProvider() as OllamaProvider;
var models = await provider.ListModelsAsync();

foreach (var model in models)
    Console.WriteLine($"Available: {model}");
```

### Download Model from Code

```csharp
var provider = new OllamaProvider();
bool success = await provider.PullModelAsync("mistral");
if (success)
    Console.WriteLine("Model downloaded!");
```

### Mix Cloud and Local

```csharp
// Use Ollama for most NPCs (free!)
AIProviderFactory.CreateOllamaProvider("llama2");
AIProviderFactory.SetDefaultProvider("ollama");

// Use GPT-4 for important boss dialogue (paid)
AIProviderFactory.CreateOpenAIProvider(apiKey);

// Create NPCs
var villager = AIFactory.CreateVillager("Tom");  // Uses Ollama
var boss = AIFactory.CreateNPC("Dragon", "boss");

// Boss uses GPT-4
AIProviderFactory.SetDefaultProvider("openai");
boss.GetComponent<AINpc>().SetProvider(AIProviderFactory.GetProvider("openai"));
```

---

## ⚙️ Performance Tuning

### Speed vs Quality

```csharp
var options = new AIRequestOptions
{
    Temperature = 0.5f,     // Lower = faster, more consistent
    MaxTokens = 100,        // Fewer tokens = faster
    TopP = 0.9f            // Lower = faster
};

string response = await provider.GenerateTextAsync(prompt, options);
```

### Recommended Settings for Games

```csharp
// For fast NPC responses (real-time gameplay)
var fastOptions = new AIRequestOptions
{
    Temperature = 0.6f,
    MaxTokens = 50,
    TopP = 0.85f
};

// For quest/story content (can be slower)
var qualityOptions = new AIRequestOptions
{
    Temperature = 0.8f,
    MaxTokens = 300,
    TopP = 0.95f
};
```

---

## 🎨 Model Personalities

Different models have different strengths:

### Llama2 (Meta)
- **Best for:** General dialogue, balanced responses
- **Personality:** Helpful, neutral, versatile
- **Use for:** General NPCs, villagers, merchants

### Mistral
- **Best for:** Creative dialogue, storytelling
- **Personality:** More creative, expressive
- **Use for:** Quest givers, storytellers, bards

### Phi (Microsoft)
- **Best for:** Speed, simple responses
- **Personality:** Concise, quick
- **Use for:** Guards, simple NPCs, background characters

### CodeLlama
- **Best for:** Technical dialogue
- **Personality:** Analytical, precise
- **Use for:** Scientists, wizards, technical NPCs

---

## 🐛 Troubleshooting

### "Cannot connect to Ollama"

**Solution 1:** Make sure Ollama is running
```bash
ollama serve
```

**Solution 2:** Check if Ollama is responding
```bash
curl http://localhost:11434/api/tags
```

**Solution 3:** Check firewall settings
```bash
# Allow port 11434
```

### "Model not found"

**Solution:** Download the model first
```bash
ollama pull llama2
```

### "Too slow / Out of memory"

**Solution 1:** Use smaller model
```bash
ollama pull phi  # Much smaller!
```

**Solution 2:** Reduce max tokens
```csharp
var options = new AIRequestOptions { MaxTokens = 50 };
```

**Solution 3:** Lower temperature
```csharp
var options = new AIRequestOptions { Temperature = 0.3f };
```

---

## 📊 Model Comparison for Games

| Model | Download | Speed | Quality | Best For |
|-------|----------|-------|---------|----------|
| tinyllama | 0.6GB | ⚡⚡⚡⚡⚡ | ⭐⭐ | Background NPCs |
| phi | 1.6GB | ⚡⚡⚡⚡ | ⭐⭐⭐ | Common NPCs |
| **llama2** | **3.8GB** | **⚡⚡⚡** | **⭐⭐⭐⭐** | **All-purpose** ⭐ |
| **mistral** | **4.1GB** | **⚡⚡⚡** | **⭐⭐⭐⭐** | **Dialogue** ⭐ |
| llama2:13b | 7.4GB | ⚡⚡ | ⭐⭐⭐⭐⭐ | Boss/Important NPCs |
| codellama | 3.8GB | ⚡⚡⭐ | ⭐⭐⭐⭐ | Tech NPCs |

⭐ = Recommended

---

## 💡 Best Practices

### 1. Cache Responses
```csharp
// Don't regenerate common greetings
private Dictionary<string, string> greetingCache = new();

public async Task<string> GetGreeting(string npcName)
{
    if (!greetingCache.ContainsKey(npcName))
    {
        greetingCache[npcName] = await provider.GenerateTextAsync(
            $"Say a greeting as {npcName}"
        );
    }
    return greetingCache[npcName];
}
```

### 2. Use Smaller Models for Background NPCs
```csharp
// Important NPCs - use better model
AIProviderFactory.CreateOllamaProvider("mistral");
var questGiver = AIFactory.CreateQuestGiver("Oracle");

// Background NPCs - use faster model
AIProviderFactory.CreateOllamaProvider("phi");
var guard = AIFactory.CreateGuard("Guard");
```

### 3. Preload Models
```bash
# Load model into memory on game start
ollama run llama2 ""
```

### 4. Rate Limit AI Calls
```csharp
// Don't call AI every frame!
brain.ThinkInterval = 3.0f; // Think every 3 seconds
```

---

## 🌟 Advantages of Ollama

### ✅ Pros
- **FREE** - No API costs ever
- **Private** - Data never leaves your computer
- **Offline** - Works without internet
- **Fast** - No network latency
- **No Limits** - Unlimited requests
- **Open Source** - Full transparency
- **Multiple Models** - 50+ models available

### ⚠️ Cons
- Requires local setup
- Uses RAM/CPU
- Slower than cloud (on CPU)
- Quality varies by model size

---

## 🎮 Complete Game Example

```csharp
using Mono3DGameEngine.AI;

public class Game1 : Game
{
    protected override void Initialize()
    {
        base.Initialize();
        
        // Setup Ollama (free, local AI!)
        AIProviderFactory.CreateOllamaProvider("llama2");
        
        // Create AI village
        var scene = new VillageScene();
        sceneManager.LoadScene(scene);
    }
}

public class VillageScene : Scene
{
    public override void Initialize()
    {
        // Camera
        var camera = new GameObject("Camera");
        camera.Transform.Position = new Vector3(0, 5, 15);
        camera.AddComponent<Camera>();
        AddGameObject(camera);
        
        // Create NPCs with local AI - no API keys needed!
        var blacksmith = AIFactory.CreateVillager("Brorn");
        blacksmith.GetComponent<AINpc>().Role = "blacksmith";
        AddGameObject(blacksmith);
        
        var merchant = AIFactory.CreateMerchant("Marcus");
        AddGameObject(merchant);
        
        var guard = AIFactory.CreateGuard("Stone");
        AddGameObject(guard);
        
        // All NPCs now have AI dialogue, memory, and personality!
        // Completely free, runs offline, data stays private!
        
        base.Initialize();
    }
}
```

---

## 🔗 Resources

- **Ollama Website:** https://ollama.ai
- **Model Library:** https://ollama.ai/library
- **Ollama GitHub:** https://github.com/ollama/ollama
- **Discord:** https://discord.gg/ollama

---

**Start using local AI in your games today - completely free!** 🦙✨

No API keys, no cloud dependencies, no limits!
