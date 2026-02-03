using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Mono3DGameEngine.AI
{
    /// <summary>
    /// OpenAI API provider implementation
    /// </summary>
    public class OpenAIProvider : IAIProvider
    {
        private readonly string _apiKey;
        private readonly string _model;
        private readonly HttpClient _httpClient;
        private const string API_URL = "https://api.openai.com/v1/chat/completions";

        public string Name => "OpenAI";
        public bool IsConnected => !string.IsNullOrEmpty(_apiKey);

        public OpenAIProvider(string apiKey, string model = "gpt-4")
        {
            _apiKey = apiKey;
            _model = model;
            _httpClient = new HttpClient();
            _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");
        }

        public async Task<string> GenerateTextAsync(string prompt, AIRequestOptions options = null)
        {
            options ??= new AIRequestOptions();
            
            var messages = new List<object>();
            if (!string.IsNullOrEmpty(options.SystemPrompt))
                messages.Add(new { role = "system", content = options.SystemPrompt });
            messages.Add(new { role = "user", content = prompt });

            var requestBody = new
            {
                model = _model,
                messages = messages,
                temperature = options.Temperature,
                max_tokens = options.MaxTokens,
                top_p = options.TopP,
                stop = options.StopSequences
            };

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(API_URL, content);
            var responseText = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                throw new Exception($"OpenAI API error: {responseText}");

            var result = JsonSerializer.Deserialize<JsonElement>(responseText);
            return result.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
        }

        public async Task<AIConversationResponse> ContinueConversationAsync(AIConversation conversation, AIRequestOptions options = null)
        {
            options ??= new AIRequestOptions();
            
            var messages = new List<object>();
            
            if (!string.IsNullOrEmpty(conversation.SystemPrompt))
                messages.Add(new { role = "system", content = conversation.SystemPrompt });
            
            foreach (var msg in conversation.Messages)
                messages.Add(new { role = msg.Role, content = msg.Content });

            var requestBody = new
            {
                model = _model,
                messages = messages,
                temperature = options.Temperature,
                max_tokens = options.MaxTokens,
                top_p = options.TopP,
                stop = options.StopSequences
            };

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(API_URL, content);
            var responseText = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                throw new Exception($"OpenAI API error: {responseText}");

            var result = JsonSerializer.Deserialize<JsonElement>(responseText);
            var choice = result.GetProperty("choices")[0];
            var messageContent = choice.GetProperty("message").GetProperty("content").GetString();
            
            conversation.AddAssistantMessage(messageContent);

            return new AIConversationResponse
            {
                Content = messageContent,
                TokensUsed = result.GetProperty("usage").GetProperty("total_tokens").GetInt32(),
                FinishReason = choice.GetProperty("finish_reason").GetString()
            };
        }

        public async Task<T> GenerateStructuredAsync<T>(string prompt, AIRequestOptions options = null) where T : class
        {
            var response = await GenerateTextAsync(prompt, options);
            return JsonSerializer.Deserialize<T>(response);
        }
    }
}
