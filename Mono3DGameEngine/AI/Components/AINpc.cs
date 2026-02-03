using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Mono3DGameEngine.Scene;
using Mono3DGameEngine.GameObjects;

namespace Mono3DGameEngine.AI.Components
{
    /// <summary>
    /// AI-powered NPC with integrated brain, dialogue, and memory
    /// </summary>
    public class AINpc : Component
    {
        public AIBrain Brain { get; private set; }
        public DialogueSystem Dialogue { get; private set; }
        public AIMemory Memory { get; private set; }
        
        public string Name { get; set; } = "NPC";
        public string Role { get; set; } = "villager";
        public string Personality { get; set; } = "friendly";
        
        private Character _character;
        private float _awarenessRadius = 10f;
        private GameObject _target;

        public float AwarenessRadius 
        { 
            get => _awarenessRadius; 
            set => _awarenessRadius = Math.Max(0.1f, value); 
        }

        public event Action<GameObject> OnPlayerDetected;
        public event Action OnPlayerLost;
        public event Action<string> OnStateChanged;

public AINpc()
    {
        // Provider will be set after construction
    }

    public void SetProvider(IAIProvider provider)
    {
        Brain = new AIBrain();
        Dialogue = new DialogueSystem();
        Memory = new AIMemory();
        
        if (provider != null)
        {
            // Note: We'll need to refactor how providers are passed to sub-components
        }
        }

        public override void Initialize()
        {
            base.Initialize();

            // Add sub-components
            _character = GameObject.GetComponent<Character>();
            if (_character == null)
                _character = GameObject.AddComponent<Character>();

            // Configure AI systems
            Brain.Personality = Personality;
            Brain.Goal = $"Act as a {Role} in the game world";
            
            Dialogue.CharacterName = Name;
            Dialogue.CharacterBackground = $"a {Personality} {Role}";

            // Hook up events
            Brain.OnDecision += OnBrainDecision;
            Dialogue.OnDialogueReceived += OnDialogueGenerated;
            Memory.OnMemoryCreated += OnNewMemory;
        }

        public override void Update(GameTime gameTime)
        {
            // Check for nearby entities
            CheckAwareness();
            
            // Update AI systems
            Brain?.Update(gameTime);
            Memory?.Update(gameTime);
        }

        /// <summary>
        /// Interact with the NPC
        /// </summary>
        public async Task<string> InteractAsync(string playerMessage = null)
        {
            Memory.RememberInteraction("Player", playerMessage ?? "approached", 0.7f);

            if (!Dialogue.IsInConversation)
                Dialogue.StartConversation();

            if (string.IsNullOrEmpty(playerMessage))
                return await Dialogue.SayAsync("Player approached");
            
            return await Dialogue.SpeakAsync(playerMessage);
        }

        /// <summary>
        /// Make the NPC perform an action based on AI decision
        /// </summary>
        public async Task<string> DecideActionAsync(string context = null)
        {
            var decision = await Brain.ThinkAsync(context);
            
            if (!string.IsNullOrEmpty(decision))
                Memory.Remember($"Decided to: {decision}", MemoryType.Goal, 0.6f);
            
            return decision;
        }

        /// <summary>
        /// Observe something in the world
        /// </summary>
        public void Observe(string observation)
        {
            Memory.Remember(observation, MemoryType.Observation, 0.5f);
            Brain.Learn(observation);
        }

        /// <summary>
        /// React to an event
        /// </summary>
        public async Task<string> ReactToAsync(string eventDescription)
        {
            Memory.Remember($"Event: {eventDescription}", MemoryType.Event, 0.6f);
            return await Brain.ThinkAsync($"React to: {eventDescription}");
        }

        /// <summary>
        /// Get NPC's current state summary
        /// </summary>
        public string GetStateSummary()
        {
            var summary = $"{Name} ({Role})\n";
            summary += $"Location: {GameObject.Transform.Position}\n";
            summary += $"Memories: {Memory.MemoryCount}\n";
            summary += $"In Conversation: {Dialogue.IsInConversation}\n";
            summary += $"Last Thought: {Brain.Recall<string>("lastThought") ?? "None"}\n";
            return summary;
        }

        private void CheckAwareness()
        {
            // This is a simplified awareness check
            // In a real implementation, you'd check against actual game objects
            // For now, we just demonstrate the concept
        }

        private void OnBrainDecision(string decision)
        {
            Brain.Remember("lastThought", decision);
        }

        private void OnDialogueGenerated(string dialogue)
        {
            Memory.Remember($"Said: {dialogue}", MemoryType.Interaction, 0.4f);
        }

        private void OnNewMemory(MemoryEntry memory)
        {
            // Could trigger behaviors based on memory importance
            if (memory.Importance > 0.8f)
            {
                // Important memory - might trigger special behavior
            }
        }
    }
}
