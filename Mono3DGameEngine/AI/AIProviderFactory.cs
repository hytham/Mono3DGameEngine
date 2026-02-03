using System;
using System.Collections.Generic;

namespace Mono3DGameEngine.AI
{
    /// <summary>
    /// Factory for creating and managing AI providers
    /// </summary>
    public static class AIProviderFactory
    {
        private static readonly Dictionary<string, IAIProvider> _providers = new Dictionary<string, IAIProvider>();
        private static IAIProvider _defaultProvider;

        /// <summary>
        /// Register an AI provider
        /// </summary>
        public static void RegisterProvider(string name, IAIProvider provider)
        {
            _providers[name] = provider;
            if (_defaultProvider == null)
                _defaultProvider = provider;
        }

        /// <summary>
        /// Get a specific provider by name
        /// </summary>
        public static IAIProvider GetProvider(string name)
        {
            return _providers.TryGetValue(name, out var provider) ? provider : null;
        }

        /// <summary>
        /// Get the default provider
        /// </summary>
        public static IAIProvider GetDefaultProvider()
        {
            return _defaultProvider;
        }

        /// <summary>
        /// Set the default provider
        /// </summary>
        public static void SetDefaultProvider(string name)
        {
            if (_providers.TryGetValue(name, out var provider))
                _defaultProvider = provider;
        }

        /// <summary>
        /// Get all registered providers
        /// </summary>
        public static IEnumerable<string> GetProviderNames()
        {
            return _providers.Keys;
        }

        /// <summary>
        /// Create OpenAI provider (requires API key)
        /// </summary>
        public static IAIProvider CreateOpenAIProvider(string apiKey, string model = "gpt-4")
        {
            var provider = new OpenAIProvider(apiKey, model);
            RegisterProvider("openai", provider);
            return provider;
        }

        /// <summary>
        /// Create Anthropic provider (requires API key)
        /// </summary>
        public static IAIProvider CreateAnthropicProvider(string apiKey, string model = "claude-3-5-sonnet-20241022")
        {
            var provider = new AnthropicProvider(apiKey, model);
            RegisterProvider("anthropic", provider);
            return provider;
        }

        /// <summary>
        /// Create Ollama provider (local, free, private!)
        /// </summary>
        /// <param name="model">Model name (e.g., "llama2", "mistral", "phi", "codellama")</param>
        /// <param name="baseUrl">Ollama server URL (default: http://localhost:11434)</param>
        public static IAIProvider CreateOllamaProvider(string model = "llama2", string baseUrl = "http://localhost:11434")
        {
            var provider = new OllamaProvider(model, baseUrl);
            RegisterProvider("ollama", provider);
            return provider;
        }

        /// <summary>
        /// Create local/mock provider for testing
        /// </summary>
        public static IAIProvider CreateMockProvider()
        {
            var provider = new MockAIProvider();
            RegisterProvider("mock", provider);
            return provider;
        }

        /// <summary>
        /// Clear all providers
        /// </summary>
        public static void ClearProviders()
        {
            _providers.Clear();
            _defaultProvider = null;
        }
    }
}
