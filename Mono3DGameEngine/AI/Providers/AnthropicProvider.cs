using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Mono3DGameEngine.AI
{
    /// <summary>
    /// Anthropic Claude API provider implementation
    /// </summary>
    public class AnthropicProvider : IAIProvider
    {
        private readonly string _apiKey;
        private readonly string _model;
        private readonly HttpClient _httpClient;
        private const string API_URL = "https://api.anthropic.com/v1/messages";

        public string Name => "Anthropic";
        public bool IsConnected => !string.IsNullOrEmpty(_apiKey);

        public AnthropicProvider(string apiKey, string model = "claude-3-5-sonnet-20241022")
        {
            _apiKey = apiKey;
            _model = model;
            _httpClient = new HttpClient();
            _httpClient.DefaultRequestHeaders.Add("x-api-key", apiKey);
            _httpClient.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");
        }

        public async Task<string> GenerateTextAsync(string prompt, AIRequestOptions options = null)
        {
            options ??= new AIRequestOptions();
            
            var messages = new List<object>
            {
                new { role = "user", content = prompt }
            };

            var requestBody = new
            {
                model = _model,
                messages = messages,
                max_tokens = options.MaxTokens,
                temperature = options.Temperature,
                top_p = options.TopP,
                system = options.SystemPrompt,
                stop_sequences = options.StopSequences
            };

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(API_URL, content);
            var responseText = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                throw new Exception($"Anthropic API error: {responseText}");

            var result = JsonSerializer.Deserialize<JsonElement>(responseText);
            return result.GetProperty("content")[0].GetProperty("text").GetString();
        }

        public async Task<AIConversationResponse> ContinueConversationAsync(AIConversation conversation, AIRequestOptions options = null)
        {
            options ??= new AIRequestOptions();
            
            var messages = new List<object>();
            foreach (var msg in conversation.Messages)
            {
                if (msg.Role != "system") // Anthropic uses separate system parameter
                    messages.Add(new { role = msg.Role, content = msg.Content });
            }

            var requestBody = new
            {
                model = _model,
                messages = messages,
                max_tokens = options.MaxTokens,
                temperature = options.Temperature,
                top_p = options.TopP,
                system = conversation.SystemPrompt ?? options.SystemPrompt,
                stop_sequences = options.StopSequences
            };

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(API_URL, content);
            var responseText = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                throw new Exception($"Anthropic API error: {responseText}");

            var result = JsonSerializer.Deserialize<JsonElement>(responseText);
            var messageContent = result.GetProperty("content")[0].GetProperty("text").GetString();
            
            conversation.AddAssistantMessage(messageContent);

            return new AIConversationResponse
            {
                Content = messageContent,
                TokensUsed = result.GetProperty("usage").GetProperty("input_tokens").GetInt32() + 
                            result.GetProperty("usage").GetProperty("output_tokens").GetInt32(),
                FinishReason = result.GetProperty("stop_reason").GetString()
            };
        }

        public async Task<T> GenerateStructuredAsync<T>(string prompt, AIRequestOptions options = null) where T : class
        {
            var response = await GenerateTextAsync(prompt, options);
            return JsonSerializer.Deserialize<T>(response);
        }
    }
}
