using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Mono3DGameEngine.Scene;

namespace Mono3DGameEngine.AI.Components
{
    /// <summary>
    /// AI memory system for NPCs to remember events, interactions, and observations
    /// </summary>
    public class AIMemory : Component
    {
        private List<MemoryEntry> _memories = new List<MemoryEntry>();
        private int _maxMemories = 100;
        private float _forgetThreshold = 0.1f; // Importance below this gets forgotten

        public int MemoryCount => _memories.Count;
        public int MaxMemories 
        { 
            get => _maxMemories; 
            set => _maxMemories = Math.Max(1, value); 
        }

        public event Action<MemoryEntry> OnMemoryCreated;
        public event Action<MemoryEntry> OnMemoryForgotten;

        /// <summary>
        /// Remember an event or observation
        /// </summary>
        public void Remember(string content, MemoryType type = MemoryType.Observation, float importance = 0.5f)
        {
            var memory = new MemoryEntry
            {
                Content = content,
                Type = type,
                Importance = importance,
                Timestamp = DateTime.UtcNow,
                AccessCount = 0
            };

            _memories.Add(memory);
            OnMemoryCreated?.Invoke(memory);

            // Forget least important memories if over limit
            if (_memories.Count > _maxMemories)
            {
                CleanupMemories();
            }
        }

        /// <summary>
        /// Remember an interaction with another entity
        /// </summary>
        public void RememberInteraction(string entityName, string interaction, float importance = 0.6f)
        {
            var content = $"Interaction with {entityName}: {interaction}";
            Remember(content, MemoryType.Interaction, importance);
        }

        /// <summary>
        /// Remember reaching a goal
        /// </summary>
        public void RememberGoalAchieved(string goal, float importance = 0.8f)
        {
            Remember($"Achieved goal: {goal}", MemoryType.Goal, importance);
        }

        /// <summary>
        /// Remember an emotional event
        /// </summary>
        public void RememberEmotion(string emotion, string reason, float importance = 0.7f)
        {
            var content = $"Felt {emotion} because: {reason}";
            Remember(content, MemoryType.Emotion, importance);
        }

        /// <summary>
        /// Recall recent memories
        /// </summary>
        public List<MemoryEntry> RecallRecent(int count = 10)
        {
            return _memories
                .OrderByDescending(m => m.Timestamp)
                .Take(count)
                .ToList();
        }

        /// <summary>
        /// Recall most important memories
        /// </summary>
        public List<MemoryEntry> RecallImportant(int count = 10)
        {
            return _memories
                .OrderByDescending(m => m.Importance)
                .Take(count)
                .ToList();
        }

        /// <summary>
        /// Recall memories of a specific type
        /// </summary>
        public List<MemoryEntry> RecallByType(MemoryType type, int count = 10)
        {
            return _memories
                .Where(m => m.Type == type)
                .OrderByDescending(m => m.Timestamp)
                .Take(count)
                .ToList();
        }

        /// <summary>
        /// Search memories by content
        /// </summary>
        public List<MemoryEntry> SearchMemories(string query)
        {
            query = query.ToLower();
            return _memories
                .Where(m => m.Content.ToLower().Contains(query))
                .OrderByDescending(m => m.Importance)
                .ToList();
        }

        /// <summary>
        /// Get a summary of all memories
        /// </summary>
        public string GetMemorySummary()
        {
            var summary = $"Total Memories: {_memories.Count}\n";
            
            foreach (MemoryType type in Enum.GetValues(typeof(MemoryType)))
            {
                var count = _memories.Count(m => m.Type == type);
                if (count > 0)
                    summary += $"{type}: {count}\n";
            }

            return summary;
        }

        /// <summary>
        /// Decay memory importance over time
        /// </summary>
        public override void Update(GameTime gameTime)
        {
            var decayRate = 0.001f; // Importance decay per second
            var deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;

            foreach (var memory in _memories)
            {
                memory.Importance = Math.Max(0f, memory.Importance - (decayRate * deltaTime));
            }
        }

        /// <summary>
        /// Clear all memories
        /// </summary>
        public void ForgetAll()
        {
            _memories.Clear();
        }

        /// <summary>
        /// Forget specific memory
        /// </summary>
        public void Forget(MemoryEntry memory)
        {
            if (_memories.Remove(memory))
                OnMemoryForgotten?.Invoke(memory);
        }

        private void CleanupMemories()
        {
            // Remove memories below importance threshold
            var toRemove = _memories
                .Where(m => m.Importance < _forgetThreshold)
                .OrderBy(m => m.Importance)
                .Take(_memories.Count - _maxMemories + 10) // Remove a few extra
                .ToList();

            foreach (var memory in toRemove)
            {
                _memories.Remove(memory);
                OnMemoryForgotten?.Invoke(memory);
            }
        }
    }

    /// <summary>
    /// Individual memory entry
    /// </summary>
    public class MemoryEntry
    {
        public string Content { get; set; }
        public MemoryType Type { get; set; }
        public float Importance { get; set; }
        public DateTime Timestamp { get; set; }
        public int AccessCount { get; set; }
        public Dictionary<string, object> Metadata { get; set; } = new Dictionary<string, object>();

        public void Access()
        {
            AccessCount++;
            Importance = Math.Min(1f, Importance + 0.05f); // Boost importance when accessed
        }
    }

    /// <summary>
    /// Types of memories
    /// </summary>
    public enum MemoryType
    {
        Observation,    // Things seen or noticed
        Interaction,    // Interactions with others
        Goal,          // Goals achieved or failed
        Emotion,       // Emotional events
        Knowledge,     // Learned facts
        Location,      // Places visited
        Event          // General events
    }
}
