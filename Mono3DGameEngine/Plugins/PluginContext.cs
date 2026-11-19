using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;

namespace Mono3DGameEngine.Plugins
{
    /// <summary>
    /// Context provided to plugins for accessing engine services and APIs.
    /// </summary>
    public class PluginContext
    {
        private Dictionary<string, object> services;
        private Dictionary<string, object> sharedData;
        private List<Action<PluginEvent>> eventListeners;

        /// <summary>
        /// Graphics device for rendering.
        /// </summary>
        public GraphicsDevice GraphicsDevice { get; set; }

        /// <summary>
        /// Game instance.
        /// </summary>
        public Microsoft.Xna.Framework.Game Game { get; set; }

        /// <summary>
        /// Content manager for loading assets.
        /// </summary>
        public Microsoft.Xna.Framework.Content.ContentManager Content { get; set; }

        /// <summary>
        /// Engine version.
        /// </summary>
        public Version EngineVersion { get; set; }

        /// <summary>
        /// Plugin manager instance.
        /// </summary>
        public PluginManager PluginManager { get; set; }

        public PluginContext()
        {
            services = new Dictionary<string, object>();
            sharedData = new Dictionary<string, object>();
            eventListeners = new List<Action<PluginEvent>>();
            EngineVersion = new Version(1, 0, 0);
        }

        // ============ Service Registration ============

        /// <summary>
        /// Registers a service that can be used by other plugins.
        /// </summary>
        public void RegisterService<T>(string name, T service) where T : class
        {
            services[name] = service;
        }

        /// <summary>
        /// Gets a registered service.
        /// </summary>
        public T GetService<T>(string name) where T : class
        {
            if (services.TryGetValue(name, out var service))
            {
                return service as T;
            }
            return null;
        }

        /// <summary>
        /// Checks if a service is registered.
        /// </summary>
        public bool HasService(string name)
        {
            return services.ContainsKey(name);
        }

        /// <summary>
        /// Unregisters a service.
        /// </summary>
        public void UnregisterService(string name)
        {
            services.Remove(name);
        }

        // ============ Shared Data ============

        /// <summary>
        /// Sets shared data that can be accessed by other plugins.
        /// </summary>
        public void SetSharedData(string key, object value)
        {
            sharedData[key] = value;
        }

        /// <summary>
        /// Gets shared data.
        /// </summary>
        public T GetSharedData<T>(string key)
        {
            if (sharedData.TryGetValue(key, out var value))
            {
                return (T)value;
            }
            return default;
        }

        /// <summary>
        /// Checks if shared data exists.
        /// </summary>
        public bool HasSharedData(string key)
        {
            return sharedData.ContainsKey(key);
        }

        // ============ Event System ============

        /// <summary>
        /// Subscribes to plugin events.
        /// </summary>
        public void Subscribe(Action<PluginEvent> listener)
        {
            if (!eventListeners.Contains(listener))
            {
                eventListeners.Add(listener);
            }
        }

        /// <summary>
        /// Unsubscribes from plugin events.
        /// </summary>
        public void Unsubscribe(Action<PluginEvent> listener)
        {
            eventListeners.Remove(listener);
        }

        /// <summary>
        /// Broadcasts an event to all listeners.
        /// </summary>
        public void BroadcastEvent(PluginEvent pluginEvent)
        {
            foreach (var listener in eventListeners.ToArray())
            {
                try
                {
                    listener(pluginEvent);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error in event listener: {ex.Message}");
                }
            }
        }

        // ============ Logging ============

        /// <summary>
        /// Logs an info message.
        /// </summary>
        public void LogInfo(string message)
        {
            Console.WriteLine($"[Plugin Info] {message}");
        }

        /// <summary>
        /// Logs a warning message.
        /// </summary>
        public void LogWarning(string message)
        {
            Console.WriteLine($"[Plugin Warning] {message}");
        }

        /// <summary>
        /// Logs an error message.
        /// </summary>
        public void LogError(string message, Exception ex = null)
        {
            Console.WriteLine($"[Plugin Error] {message}");
            if (ex != null)
            {
                Console.WriteLine($"  Exception: {ex.Message}");
            }
        }
    }

    /// <summary>
    /// Represents an event that can be broadcast to plugins.
    /// </summary>
    public class PluginEvent
    {
        public string EventType { get; set; }
        public string Source { get; set; }
        public Dictionary<string, object> Data { get; set; }
        public DateTime Timestamp { get; set; }

        public PluginEvent(string eventType, string source = null)
        {
            EventType = eventType;
            Source = source ?? "Unknown";
            Data = new Dictionary<string, object>();
            Timestamp = DateTime.UtcNow;
        }

        public void SetData(string key, object value)
        {
            Data[key] = value;
        }

        public T GetData<T>(string key)
        {
            if (Data.TryGetValue(key, out var value))
            {
                return (T)value;
            }
            return default;
        }
    }

    /// <summary>
    /// Common event types for plugins.
    /// </summary>
    public static class PluginEventTypes
    {
        public const string PluginLoaded = "PluginLoaded";
        public const string PluginUnloaded = "PluginUnloaded";
        public const string PluginError = "PluginError";
        public const string SceneLoaded = "SceneLoaded";
        public const string SceneUnloaded = "SceneUnloaded";
        public const string GameStarted = "GameStarted";
        public const string GameEnded = "GameEnded";
        public const string AssetLoaded = "AssetLoaded";
        public const string AssetUnloaded = "AssetUnloaded";
        public const string ConfigChanged = "ConfigChanged";
    }
}
