using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Mono3DGameEngine.AI
{
    /// <summary>
    /// Base interface for AI/LLM providers (OpenAI, Anthropic, local models, etc.)
    /// </summary>
    public interface IAIProvider
    {
        string Name { get; }
        bool IsConnected { get; }
        
        Task<string> GenerateTextAsync(string prompt, AIRequestOptions options = null);
        Task<AIConversationResponse> ContinueConversationAsync(AIConversation conversation, AIRequestOptions options = null);
        Task<T> GenerateStructuredAsync<T>(string prompt, AIRequestOptions options = null) where T : class;
    }

    /// <summary>
    /// Options for AI requests
    /// </summary>
    public class AIRequestOptions
    {
        public float Temperature { get; set; } = 0.7f;
        public int MaxTokens { get; set; } = 1000;
        public float TopP { get; set; } = 1.0f;
        public string[] StopSequences { get; set; }
        public string SystemPrompt { get; set; }
        public Dictionary<string, object> CustomParameters { get; set; }
    }

    /// <summary>
    /// Represents a conversation with an AI
    /// </summary>
    public class AIConversation
    {
        public string Id { get; set; }
        public List<AIMessage> Messages { get; set; } = new List<AIMessage>();
        public string SystemPrompt { get; set; }
        public Dictionary<string, object> Context { get; set; } = new Dictionary<string, object>();

        public void AddUserMessage(string content)
        {
            Messages.Add(new AIMessage { Role = "user", Content = content, Timestamp = DateTime.UtcNow });
        }

        public void AddAssistantMessage(string content)
        {
            Messages.Add(new AIMessage { Role = "assistant", Content = content, Timestamp = DateTime.UtcNow });
        }

        public void AddSystemMessage(string content)
        {
            Messages.Add(new AIMessage { Role = "system", Content = content, Timestamp = DateTime.UtcNow });
        }

        public string GetLastAssistantMessage()
        {
            for (int i = Messages.Count - 1; i >= 0; i--)
            {
                if (Messages[i].Role == "assistant")
                    return Messages[i].Content;
            }
            return null;
        }
    }

    /// <summary>
    /// Individual message in a conversation
    /// </summary>
    public class AIMessage
    {
        public string Role { get; set; } // "user", "assistant", "system"
        public string Content { get; set; }
        public DateTime Timestamp { get; set; }
        public Dictionary<string, object> Metadata { get; set; } = new Dictionary<string, object>();
    }

    /// <summary>
    /// Response from AI conversation
    /// </summary>
    public class AIConversationResponse
    {
        public string Content { get; set; }
        public int TokensUsed { get; set; }
        public string FinishReason { get; set; }
        public Dictionary<string, object> Metadata { get; set; } = new Dictionary<string, object>();
    }

    /// <summary>
    /// AI streaming response for real-time text generation
    /// </summary>
    public class AIStreamResponse
    {
        public event Action<string> OnTextChunk;
        public event Action<AIConversationResponse> OnComplete;
        public event Action<Exception> OnError;

        internal void EmitChunk(string text) => OnTextChunk?.Invoke(text);
        internal void EmitComplete(AIConversationResponse response) => OnComplete?.Invoke(response);
        internal void EmitError(Exception error) => OnError?.Invoke(error);
    }
}
