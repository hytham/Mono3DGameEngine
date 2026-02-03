using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Mono3DGameEngine.Scene;

namespace Mono3DGameEngine.AI.Components
{
    /// <summary>
    /// AI-powered dynamic dialogue system
    /// </summary>
    public class DialogueSystem : Component
    {
        private IAIProvider _provider;
        private AIConversation _conversation;
        private Queue<string> _dialogueQueue = new Queue<string>();

        public string CharacterName { get; set; } = "NPC";
        public string CharacterBackground { get; set; } = "a friendly character";
        public string CurrentTopic { get; set; }
        public bool IsInConversation { get; private set; }
        public bool IsProcessing { get; private set; }
        public string LastResponse { get; private set; }

        public event Action<string> OnDialogueReceived;
        public event Action OnConversationStarted;
        public event Action OnConversationEnded;

public DialogueSystem()
    {
        _provider = AIProviderFactory.GetDefaultProvider();
        }

        /// <summary>
        /// Start a conversation
        /// </summary>
        public void StartConversation(string topic = null)
        {
            if (IsInConversation)
                return;

            CurrentTopic = topic;
            IsInConversation = true;
            
            _conversation = new AIConversation
            {
                Id = Guid.NewGuid().ToString(),
                SystemPrompt = BuildCharacterPrompt()
            };

            OnConversationStarted?.Invoke();

            // Initial greeting
            _ = SayAsync($"Hello! {(string.IsNullOrEmpty(topic) ? "" : $"Let's talk about {topic}.")}");
        }

        /// <summary>
        /// End the current conversation
        /// </summary>
        public void EndConversation()
        {
            if (!IsInConversation)
                return;

            IsInConversation = false;
            _conversation = null;
            _dialogueQueue.Clear();
            OnConversationEnded?.Invoke();
        }

        /// <summary>
        /// Player speaks to the character
        /// </summary>
        public async Task<string> SpeakAsync(string message)
        {
            if (!IsInConversation || IsProcessing || _provider == null)
                return null;

            IsProcessing = true;

            try
            {
                _conversation.AddUserMessage(message);

                var options = new AIRequestOptions
                {
                    Temperature = 0.8f,
                    MaxTokens = 300,
                    SystemPrompt = BuildCharacterPrompt()
                };

                var response = await _provider.ContinueConversationAsync(_conversation, options);
                LastResponse = response.Content;
                
                OnDialogueReceived?.Invoke(response.Content);
                
                return response.Content;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Dialogue error: {ex.Message}");
                return "I'm having trouble understanding you right now.";
            }
            finally
            {
                IsProcessing = false;
            }
        }

        /// <summary>
        /// Character initiates dialogue
        /// </summary>
        public async Task<string> SayAsync(string context)
        {
            if (_provider == null)
                return null;

            var prompt = $"As {CharacterName}, say something appropriate for this context: {context}";
            
            var options = new AIRequestOptions
            {
                Temperature = 0.8f,
                MaxTokens = 200,
                SystemPrompt = BuildCharacterPrompt()
            };

            var response = await _provider.GenerateTextAsync(prompt, options);
            LastResponse = response;
            OnDialogueReceived?.Invoke(response);
            
            return response;
        }

        /// <summary>
        /// Ask the character a specific question
        /// </summary>
        public async Task<string> AskAboutAsync(string topic)
        {
            return await SpeakAsync($"Tell me about {topic}");
        }

        /// <summary>
        /// Get character's opinion on something
        /// </summary>
        public async Task<string> GetOpinionAsync(string subject)
        {
            return await SpeakAsync($"What do you think about {subject}?");
        }

        /// <summary>
        /// Set conversation context
        /// </summary>
        public void SetContext(string key, object value)
        {
            if (_conversation != null)
                _conversation.Context[key] = value;
        }

        private string BuildCharacterPrompt()
        {
            var prompt = $"You are {CharacterName}, {CharacterBackground}. ";
            prompt += "Speak in character with appropriate personality and knowledge. ";
            prompt += "Keep responses conversational and concise (2-4 sentences). ";
            
            if (!string.IsNullOrEmpty(CurrentTopic))
                prompt += $"Current topic: {CurrentTopic}. ";

            if (_conversation != null && _conversation.Context.Count > 0)
                prompt += "Context: " + string.Join(", ", _conversation.Context.Keys);

            return prompt;
        }
    }
}
