using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Mono3DGameEngine.Scene;

namespace Mono3DGameEngine.AI.Components
{
    /// <summary>
    /// AI-powered decision making component for NPCs and game objects
    /// </summary>
    public class AIBrain : Component
    {
        private IAIProvider _provider;
        private AIConversation _thoughtProcess;
        private float _thinkInterval = 1.0f;
        private float _thinkTimer = 0f;
        private bool _isThinking = false;

        public string Personality { get; set; } = "friendly and helpful";
        public string Goal { get; set; } = "interact with the player";
        public List<string> KnownFacts { get; set; } = new List<string>();
        public Dictionary<string, object> Memory { get; set; } = new Dictionary<string, object>();
        
        public float ThinkInterval 
        { 
            get => _thinkInterval; 
            set => _thinkInterval = Math.Max(0.1f, value); 
        }

        public event Action<string> OnThought;
        public event Action<string> OnDecision;

public AIBrain()
    {
        _provider = AIProviderFactory.GetDefaultProvider();
            _thoughtProcess = new AIConversation
            {
                Id = Guid.NewGuid().ToString(),
                SystemPrompt = BuildSystemPrompt()
            };
        }

        public override void Update(GameTime gameTime)
        {
            if (_provider == null || _isThinking)
                return;

            _thinkTimer += (float)gameTime.ElapsedGameTime.TotalSeconds;
            
            if (_thinkTimer >= _thinkInterval)
            {
                _thinkTimer = 0f;
                _ = ThinkAsync();
            }
        }

        /// <summary>
        /// Process thoughts and make decisions
        /// </summary>
        public async Task<string> ThinkAsync(string stimulus = null)
        {
            if (_isThinking || _provider == null)
                return null;

            _isThinking = true;

            try
            {
                var prompt = BuildThoughtPrompt(stimulus);
                _thoughtProcess.AddUserMessage(prompt);

                var options = new AIRequestOptions
                {
                    Temperature = 0.7f,
                    MaxTokens = 200,
                    SystemPrompt = BuildSystemPrompt()
                };

                var response = await _provider.ContinueConversationAsync(_thoughtProcess, options);
                
                OnThought?.Invoke(response.Content);
                OnDecision?.Invoke(response.Content);

                return response.Content;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"AI Brain error: {ex.Message}");
                return null;
            }
            finally
            {
                _isThinking = false;
            }
        }

        /// <summary>
        /// Ask the AI a direct question
        /// </summary>
        public async Task<string> AskAsync(string question)
        {
            if (_provider == null)
                return null;

            var options = new AIRequestOptions
            {
                Temperature = 0.7f,
                MaxTokens = 300,
                SystemPrompt = BuildSystemPrompt()
            };

            return await _provider.GenerateTextAsync(question, options);
        }

        /// <summary>
        /// Remember a fact
        /// </summary>
        public void Learn(string fact)
        {
            if (!KnownFacts.Contains(fact))
                KnownFacts.Add(fact);
        }

        /// <summary>
        /// Store information in memory
        /// </summary>
        public void Remember(string key, object value)
        {
            Memory[key] = value;
        }

        /// <summary>
        /// Retrieve information from memory
        /// </summary>
        public T Recall<T>(string key)
        {
            if (Memory.TryGetValue(key, out var value) && value is T typedValue)
                return typedValue;
            return default(T);
        }

        /// <summary>
        /// Clear all thoughts and memories
        /// </summary>
        public void ClearMemory()
        {
            _thoughtProcess.Messages.Clear();
            KnownFacts.Clear();
            Memory.Clear();
        }

        private string BuildSystemPrompt()
        {
            var prompt = $"You are an AI controlling a game character. Your personality is: {Personality}. ";
            prompt += $"Your current goal is: {Goal}. ";
            
            if (KnownFacts.Count > 0)
            {
                prompt += "You know these facts: " + string.Join(", ", KnownFacts) + ". ";
            }

            prompt += "Respond concisely with your thoughts and intended actions.";
            return prompt;
        }

        private string BuildThoughtPrompt(string stimulus)
        {
            var prompt = "Current situation: ";
            
            if (GameObject != null)
            {
                var pos = GameObject.Transform.Position;
                prompt += $"I am at position ({pos.X:F1}, {pos.Y:F1}, {pos.Z:F1}). ";
            }

            if (!string.IsNullOrEmpty(stimulus))
                prompt += $"Stimulus: {stimulus}. ";

            if (Memory.Count > 0)
                prompt += $"I remember {Memory.Count} pieces of information. ";

            prompt += "What should I think about or do next?";
            return prompt;
        }
    }
}
