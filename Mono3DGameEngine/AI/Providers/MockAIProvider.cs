using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Mono3DGameEngine.AI
{
    /// <summary>
    /// Mock AI provider for testing and development without API keys
    /// </summary>
    public class MockAIProvider : IAIProvider
    {
        private readonly Random _random = new Random();
        private readonly List<string> _responses = new List<string>
        {
            "Hello! I'm a mock AI. I understand your request.",
            "That's an interesting question. Let me help you with that.",
            "I see what you mean. Here's my perspective on that.",
            "Great idea! I think we should explore that further.",
            "I'm processing your request. This is a simulated response.",
        };

        public string Name => "Mock AI Provider";
        public bool IsConnected => true;

        public Task<string> GenerateTextAsync(string prompt, AIRequestOptions options = null)
        {
            // Simulate processing delay
            Task.Delay(500).Wait();
            
            var response = _responses[_random.Next(_responses.Count)];
            response += $"\n\nYou asked: \"{prompt.Substring(0, Math.Min(50, prompt.Length))}...\"";
            
            return Task.FromResult(response);
        }

        public Task<AIConversationResponse> ContinueConversationAsync(AIConversation conversation, AIRequestOptions options = null)
        {
            // Simulate processing delay
            Task.Delay(500).Wait();
            
            var lastMessage = conversation.Messages[conversation.Messages.Count - 1].Content;
            var response = _responses[_random.Next(_responses.Count)];
            response += $"\n\nRegarding your message: \"{lastMessage.Substring(0, Math.Min(50, lastMessage.Length))}...\"";
            
            conversation.AddAssistantMessage(response);
            
            return Task.FromResult(new AIConversationResponse
            {
                Content = response,
                TokensUsed = response.Length / 4, // Rough estimate
                FinishReason = "stop"
            });
        }

        public Task<T> GenerateStructuredAsync<T>(string prompt, AIRequestOptions options = null) where T : class
        {
            // Return a default instance
            return Task.FromResult(Activator.CreateInstance<T>());
        }

        /// <summary>
        /// Add custom responses for specific scenarios
        /// </summary>
        public void AddCustomResponse(string response)
        {
            _responses.Add(response);
        }

        /// <summary>
        /// Clear all responses
        /// </summary>
        public void ClearResponses()
        {
            _responses.Clear();
        }
    }
}
