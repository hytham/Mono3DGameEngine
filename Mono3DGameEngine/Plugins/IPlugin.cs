using System;
using System.Collections.Generic;

namespace Mono3DGameEngine.Plugins
{
    /// <summary>
    /// Plugin metadata containing information about the plugin.
    /// </summary>
    public class PluginMetadata
    {
        /// <summary>
        /// Unique identifier for the plugin.
        /// </summary>
        public string Id { get; set; }

        /// <summary>
        /// Display name of the plugin.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Plugin version.
        /// </summary>
        public Version Version { get; set; }

        /// <summary>
        /// Plugin author/developer.
        /// </summary>
        public string Author { get; set; }

        /// <summary>
        /// Description of what the plugin does.
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// Minimum engine version required.
        /// </summary>
        public Version MinEngineVersion { get; set; }

        /// <summary>
        /// Maximum engine version supported (null = no limit).
        /// </summary>
        public Version MaxEngineVersion { get; set; }

        /// <summary>
        /// List of plugin IDs that this plugin depends on.
        /// </summary>
        public List<string> Dependencies { get; set; }

        /// <summary>
        /// Tags/categories for the plugin.
        /// </summary>
        public List<string> Tags { get; set; }

        /// <summary>
        /// Website or documentation URL.
        /// </summary>
        public string Website { get; set; }

        public PluginMetadata()
        {
            Dependencies = new List<string>();
            Tags = new List<string>();
        }
    }

    /// <summary>
    /// Base interface that all plugins must implement.
    /// </summary>
    public interface IPlugin
    {
        /// <summary>
        /// Gets the plugin metadata.
        /// </summary>
        PluginMetadata Metadata { get; }

        /// <summary>
        /// Called when the plugin is loaded but before initialization.
        /// Use this to register services, components, etc.
        /// </summary>
        void OnLoad(PluginContext context);

        /// <summary>
        /// Called when the plugin is initialized and ready to use.
        /// All dependencies are guaranteed to be loaded at this point.
        /// </summary>
        void OnInitialize(PluginContext context);

        /// <summary>
        /// Called every frame. Use sparingly for performance.
        /// </summary>
        void OnUpdate(PluginContext context, float deltaTime);

        /// <summary>
        /// Called when the plugin is being unloaded.
        /// Clean up resources here.
        /// </summary>
        void OnUnload(PluginContext context);

        /// <summary>
        /// Called when the plugin should reload its configuration.
        /// </summary>
        void OnReload(PluginContext context);
    }

    /// <summary>
    /// Base class for plugins providing default implementations.
    /// </summary>
    public abstract class Plugin : IPlugin
    {
        private PluginMetadata metadata;

        public PluginMetadata Metadata
        {
            get
            {
                if (metadata == null)
                {
                    metadata = CreateMetadata();
                }
                return metadata;
            }
        }

        /// <summary>
        /// Override this to provide plugin metadata.
        /// </summary>
        protected abstract PluginMetadata CreateMetadata();

        public virtual void OnLoad(PluginContext context)
        {
            // Default implementation - do nothing
        }

        public virtual void OnInitialize(PluginContext context)
        {
            // Default implementation - do nothing
        }

        public virtual void OnUpdate(PluginContext context, float deltaTime)
        {
            // Default implementation - do nothing
        }

        public virtual void OnUnload(PluginContext context)
        {
            // Default implementation - do nothing
        }

        public virtual void OnReload(PluginContext context)
        {
            // Default implementation - do nothing
        }
    }

    /// <summary>
    /// Attribute to mark a class as a plugin for auto-discovery.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class)]
    public class PluginAttribute : Attribute
    {
        public string Id { get; set; }
        public string Name { get; set; }

        public PluginAttribute(string id, string name)
        {
            Id = id;
            Name = name;
        }
    }

    /// <summary>
    /// Plugin load priority.
    /// </summary>
    public enum PluginPriority
    {
        VeryLow = 0,
        Low = 25,
        Normal = 50,
        High = 75,
        VeryHigh = 100,
        Critical = 200
    }

    /// <summary>
    /// Current state of a plugin.
    /// </summary>
    public enum PluginState
    {
        NotLoaded,
        Loading,
        Loaded,
        Initializing,
        Active,
        Error,
        Unloading,
        Unloaded
    }

    /// <summary>
    /// Wrapper for a loaded plugin instance.
    /// </summary>
    public class LoadedPlugin
    {
        public IPlugin Instance { get; set; }
        public PluginState State { get; set; }
        public PluginPriority Priority { get; set; }
        public Exception LastError { get; set; }
        public DateTime LoadedAt { get; set; }
        public bool IsEnabled { get; set; }

        public LoadedPlugin(IPlugin instance, PluginPriority priority = PluginPriority.Normal)
        {
            Instance = instance;
            State = PluginState.NotLoaded;
            Priority = priority;
            IsEnabled = true;
            LoadedAt = DateTime.UtcNow;
        }
    }
}
