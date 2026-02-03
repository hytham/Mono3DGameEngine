using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Mono3DGameEngine.AI
{
    /// <summary>
    /// Ollama local AI provider implementation
    /// Runs LLMs locally (Llama 2, Mistral, Phi, etc.) - Free and private!
    /// </summary>
    public class OllamaProvider : IAIProvider
    {
        private readonly string _baseUrl;
        private readonly string _model;
        private readonly HttpClient _httpClient;

        public string Name => "Ollama";
        public bool IsConnected { get; private set; }

        /// <summary>
        /// Create Ollama provider
        /// </summary>
        /// <param name="model">Model name (e.g., "llama2", "mistral", "phi")</param>
        /// <param name="baseUrl">Ollama server URL (default: http://localhost:11434)</param>
        public OllamaProvider(string model = "llama2", string baseUrl = "http://localhost:11434")
        {
            _model = model;
            _baseUrl = baseUrl.TrimEnd('/');
            _httpClient = new HttpClient();
            _httpClient.Timeout = TimeSpan.FromMinutes(2); // Local models can be slower
            
            // Check connection
            _ = CheckConnectionAsync();
        }

        private async Task CheckConnectionAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync($"{_baseUrl}/api/tags");
                IsConnected = response.IsSuccessStatusCode;
            }
            catch
            {
                IsConnected = false;
            }
        }

        public async Task<string> GenerateTextAsync(string prompt, AIRequestOptions options = null)
        {
            options ??= new AIRequestOptions();

            var systemPrompt = options.SystemPrompt ?? "";
            var fullPrompt = string.IsNullOrEmpty(systemPrompt) 
                ? prompt 
                : $"{systemPrompt}\n\n{prompt}";

            var requestBody = new
            {
                model = _model,
                prompt = fullPrompt,
                stream = false,
                options = new
                {
                    temperature = options.Temperature,
                    num_predict = options.MaxTokens,
                    top_p = options.TopP,
                    stop = options.StopSequences
                }
            };

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            try
            {
                var response = await _httpClient.PostAsync($"{_baseUrl}/api/generate", content);
                var responseText = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    IsConnected = false;
                    throw new Exception($"Ollama API error: {responseText}");
                }

                IsConnected = true;
                var result = JsonSerializer.Deserialize<JsonElement>(responseText);
                return result.GetProperty("response").GetString();
            }
            catch (HttpRequestException)
            {
                IsConnected = false;
                throw new Exception("Cannot connect to Ollama. Make sure Ollama is running (ollama serve).");
            }
        }

        public async Task<AIConversationResponse> ContinueConversationAsync(AIConversation conversation, AIRequestOptions options = null)
        {
            options ??= new AIRequestOptions();

            // Build conversation history
            var messages = new StringBuilder();
            
            if (!string.IsNullOrEmpty(conversation.SystemPrompt))
                messages.AppendLine($"System: {conversation.SystemPrompt}");

            foreach (var msg in conversation.Messages)
            {
                var role = msg.Role == "user" ? "Human" : "Assistant";
                messages.AppendLine($"{role}: {msg.Content}");
            }
            
            messages.Append("Assistant:");

            var requestBody = new
            {
                model = _model,
                prompt = messages.ToString(),
                stream = false,
                options = new
                {
                    temperature = options.Temperature,
                    num_predict = options.MaxTokens,
                    top_p = options.TopP,
                    stop = options.StopSequences ?? new[] { "Human:", "User:" }
                }
            };

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            try
            {
                var response = await _httpClient.PostAsync($"{_baseUrl}/api/generate", content);
                var responseText = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    IsConnected = false;
                    throw new Exception($"Ollama API error: {responseText}");
                }

                IsConnected = true;
                var result = JsonSerializer.Deserialize<JsonElement>(responseText);
                var messageContent = result.GetProperty("response").GetString().Trim();
                
                conversation.AddAssistantMessage(messageContent);

                return new AIConversationResponse
                {
                    Content = messageContent,
                    TokensUsed = result.GetProperty("eval_count").GetInt32(),
                    FinishReason = result.GetProperty("done").GetBoolean() ? "stop" : "length"
                };
            }
            catch (HttpRequestException)
            {
                IsConnected = false;
                throw new Exception("Cannot connect to Ollama. Make sure Ollama is running (ollama serve).");
            }
        }

        public async Task<T> GenerateStructuredAsync<T>(string prompt, AIRequestOptions options = null) where T : class
        {
            var response = await GenerateTextAsync(prompt + "\n\nRespond with valid JSON only.", options);
            
            // Try to extract JSON from response
            var jsonStart = response.IndexOf('{');
            var jsonEnd = response.LastIndexOf('}') + 1;
            
            if (jsonStart >= 0 && jsonEnd > jsonStart)
            {
                var json = response.Substring(jsonStart, jsonEnd - jsonStart);
                return JsonSerializer.Deserialize<T>(json);
            }

            return JsonSerializer.Deserialize<T>(response);
        }

        /// <summary>
        /// List available models on the Ollama server
        /// </summary>
        public async Task<List<string>> ListModelsAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync($"{_baseUrl}/api/tags");
                var responseText = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                    return new List<string>();

                var result = JsonSerializer.Deserialize<JsonElement>(responseText);
                var models = new List<string>();

                if (result.TryGetProperty("models", out var modelsArray))
                {
                    foreach (var model in modelsArray.EnumerateArray())
                    {
                        if (model.TryGetProperty("name", out var name))
                            models.Add(name.GetString());
                    }
                }

                return models;
            }
            catch
            {
                return new List<string>();
            }
        }

        /// <summary>
        /// Pull/download a model from Ollama library
        /// </summary>
        public async Task<bool> PullModelAsync(string modelName)
        {
            try
            {
                var requestBody = new { name = modelName };
                var json = JsonSerializer.Serialize(requestBody);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync($"{_baseUrl}/api/pull", content);
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }
    }
}
