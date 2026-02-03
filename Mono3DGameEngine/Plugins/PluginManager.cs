using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace Mono3DGameEngine.Plugins
{
    /// <summary>
    /// Manages loading, initialization, and lifecycle of plugins.
    /// </summary>
    public class PluginManager
    {
        private Dictionary<string, LoadedPlugin> plugins;
        private PluginContext context;
        private List<string> pluginDirectories;
        private bool isInitialized;

        public IReadOnlyDictionary<string, LoadedPlugin> Plugins => plugins;
        public PluginContext Context => context;
        public bool IsInitialized => isInitialized;

        public PluginManager(PluginContext context = null)
        {
            this.context = context ?? new PluginContext();
            this.context.PluginManager = this;
            this.plugins = new Dictionary<string, LoadedPlugin>();
            this.pluginDirectories = new List<string>();
        }

        /// <summary>
        /// Adds a directory to search for plugins.
        /// </summary>
        public void AddPluginDirectory(string directory)
        {
            if (Directory.Exists(directory) && !pluginDirectories.Contains(directory))
            {
                pluginDirectories.Add(directory);
            }
        }

        /// <summary>
        /// Loads a plugin instance directly.
        /// </summary>
        public void LoadPlugin(IPlugin plugin, PluginPriority priority = PluginPriority.Normal)
        {
            if (plugin == null)
                throw new ArgumentNullException(nameof(plugin));

            var metadata = plugin.Metadata;
            if (string.IsNullOrEmpty(metadata.Id))
                throw new InvalidOperationException("Plugin must have an ID");

            if (plugins.ContainsKey(metadata.Id))
            {
                context.LogWarning($"Plugin '{metadata.Id}' is already loaded");
                return;
            }

            var loadedPlugin = new LoadedPlugin(plugin, priority);
            plugins[metadata.Id] = loadedPlugin;

            try
            {
                // Check engine version compatibility
                if (metadata.MinEngineVersion != null && context.EngineVersion < metadata.MinEngineVersion)
                {
                    throw new InvalidOperationException(
                        $"Plugin requires engine version {metadata.MinEngineVersion} or higher, current version is {context.EngineVersion}");
                }

                if (metadata.MaxEngineVersion != null && context.EngineVersion > metadata.MaxEngineVersion)
                {
                    throw new InvalidOperationException(
                        $"Plugin is not compatible with engine version {context.EngineVersion}, maximum supported version is {metadata.MaxEngineVersion}");
                }

                // Load plugin
                loadedPlugin.State = PluginState.Loading;
                plugin.OnLoad(context);
                loadedPlugin.State = PluginState.Loaded;

                context.LogInfo($"Loaded plugin: {metadata.Name} v{metadata.Version} by {metadata.Author}");

                // Broadcast event
                var loadEvent = new PluginEvent(PluginEventTypes.PluginLoaded, metadata.Id);
                loadEvent.SetData("PluginId", metadata.Id);
                loadEvent.SetData("PluginName", metadata.Name);
                context.BroadcastEvent(loadEvent);
            }
            catch (Exception ex)
            {
                loadedPlugin.State = PluginState.Error;
                loadedPlugin.LastError = ex;
                context.LogError($"Failed to load plugin '{metadata.Id}': {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Loads plugins from assemblies in plugin directories.
        /// </summary>
        public void DiscoverAndLoadPlugins()
        {
            foreach (var directory in pluginDirectories)
            {
                if (!Directory.Exists(directory))
                    continue;

                var dllFiles = Directory.GetFiles(directory, "*.dll", SearchOption.AllDirectories);
                
                foreach (var dllFile in dllFiles)
                {
                    try
                    {
                        LoadPluginsFromAssembly(dllFile);
                    }
                    catch (Exception ex)
                    {
                        context.LogError($"Failed to load plugins from {dllFile}: {ex.Message}", ex);
                    }
                }
            }
        }

        private void LoadPluginsFromAssembly(string assemblyPath)
        {
            Assembly assembly = Assembly.LoadFrom(assemblyPath);
            
            foreach (Type type in assembly.GetTypes())
            {
                if (typeof(IPlugin).IsAssignableFrom(type) && !type.IsInterface && !type.IsAbstract)
                {
                    try
                    {
                        var plugin = (IPlugin)Activator.CreateInstance(type);
                        LoadPlugin(plugin);
                    }
                    catch (Exception ex)
                    {
                        context.LogError($"Failed to instantiate plugin from type {type.FullName}: {ex.Message}", ex);
                    }
                }
            }
        }

        /// <summary>
        /// Initializes all loaded plugins in dependency order.
        /// </summary>
        public void InitializePlugins()
        {
            if (isInitialized)
            {
                context.LogWarning("Plugins are already initialized");
                return;
            }

            var sortedPlugins = TopologicalSort();

            foreach (var pluginId in sortedPlugins)
            {
                if (!plugins.TryGetValue(pluginId, out var loadedPlugin))
                    continue;

                if (!loadedPlugin.IsEnabled || loadedPlugin.State != PluginState.Loaded)
                    continue;

                try
                {
                    loadedPlugin.State = PluginState.Initializing;
                    loadedPlugin.Instance.OnInitialize(context);
                    loadedPlugin.State = PluginState.Active;
                    
                    context.LogInfo($"Initialized plugin: {loadedPlugin.Instance.Metadata.Name}");
                }
                catch (Exception ex)
                {
                    loadedPlugin.State = PluginState.Error;
                    loadedPlugin.LastError = ex;
                    context.LogError($"Failed to initialize plugin '{pluginId}': {ex.Message}", ex);
                }
            }

            isInitialized = true;
        }

        /// <summary>
        /// Updates all active plugins.
        /// </summary>
        public void UpdatePlugins(float deltaTime)
        {
            foreach (var loadedPlugin in plugins.Values.OrderByDescending(p => p.Priority))
            {
                if (!loadedPlugin.IsEnabled || loadedPlugin.State != PluginState.Active)
                    continue;

                try
                {
                    loadedPlugin.Instance.OnUpdate(context, deltaTime);
                }
                catch (Exception ex)
                {
                    loadedPlugin.State = PluginState.Error;
                    loadedPlugin.LastError = ex;
                    context.LogError($"Error updating plugin '{loadedPlugin.Instance.Metadata.Id}': {ex.Message}", ex);
                }
            }
        }

        /// <summary>
        /// Unloads a specific plugin.
        /// </summary>
        public void UnloadPlugin(string pluginId)
        {
            if (!plugins.TryGetValue(pluginId, out var loadedPlugin))
            {
                context.LogWarning($"Plugin '{pluginId}' is not loaded");
                return;
            }

            try
            {
                loadedPlugin.State = PluginState.Unloading;
                loadedPlugin.Instance.OnUnload(context);
                loadedPlugin.State = PluginState.Unloaded;

                plugins.Remove(pluginId);

                context.LogInfo($"Unloaded plugin: {loadedPlugin.Instance.Metadata.Name}");

                // Broadcast event
                var unloadEvent = new PluginEvent(PluginEventTypes.PluginUnloaded, pluginId);
                context.BroadcastEvent(unloadEvent);
            }
            catch (Exception ex)
            {
                loadedPlugin.State = PluginState.Error;
                loadedPlugin.LastError = ex;
                context.LogError($"Failed to unload plugin '{pluginId}': {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Unloads all plugins.
        /// </summary>
        public void UnloadAllPlugins()
        {
            var pluginIds = plugins.Keys.ToList();
            
            // Unload in reverse dependency order
            pluginIds.Reverse();
            
            foreach (var pluginId in pluginIds)
            {
                UnloadPlugin(pluginId);
            }

            isInitialized = false;
        }

        /// <summary>
        /// Reloads a specific plugin.
        /// </summary>
        public void ReloadPlugin(string pluginId)
        {
            if (!plugins.TryGetValue(pluginId, out var loadedPlugin))
            {
                context.LogWarning($"Plugin '{pluginId}' is not loaded");
                return;
            }

            try
            {
                loadedPlugin.Instance.OnReload(context);
                context.LogInfo($"Reloaded plugin: {loadedPlugin.Instance.Metadata.Name}");
            }
            catch (Exception ex)
            {
                loadedPlugin.State = PluginState.Error;
                loadedPlugin.LastError = ex;
                context.LogError($"Failed to reload plugin '{pluginId}': {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Gets a plugin by ID.
        /// </summary>
        public IPlugin GetPlugin(string pluginId)
        {
            return plugins.TryGetValue(pluginId, out var loadedPlugin) ? loadedPlugin.Instance : null;
        }

        /// <summary>
        /// Gets a plugin of a specific type.
        /// </summary>
        public T GetPlugin<T>() where T : class, IPlugin
        {
            foreach (var loadedPlugin in plugins.Values)
            {
                if (loadedPlugin.Instance is T plugin)
                    return plugin;
            }
            return null;
        }

        /// <summary>
        /// Checks if a plugin is loaded.
        /// </summary>
        public bool IsPluginLoaded(string pluginId)
        {
            return plugins.ContainsKey(pluginId);
        }

        /// <summary>
        /// Enables a plugin.
        /// </summary>
        public void EnablePlugin(string pluginId)
        {
            if (plugins.TryGetValue(pluginId, out var loadedPlugin))
            {
                loadedPlugin.IsEnabled = true;
            }
        }

        /// <summary>
        /// Disables a plugin without unloading it.
        /// </summary>
        public void DisablePlugin(string pluginId)
        {
            if (plugins.TryGetValue(pluginId, out var loadedPlugin))
            {
                loadedPlugin.IsEnabled = false;
            }
        }

        /// <summary>
        /// Gets plugin load order using topological sort based on dependencies.
        /// </summary>
        private List<string> TopologicalSort()
        {
            var sorted = new List<string>();
            var visited = new HashSet<string>();
            var visiting = new HashSet<string>();

            foreach (var pluginId in plugins.Keys)
            {
                if (!visited.Contains(pluginId))
                {
                    Visit(pluginId, visited, visiting, sorted);
                }
            }

            return sorted;
        }

        private void Visit(string pluginId, HashSet<string> visited, HashSet<string> visiting, List<string> sorted)
        {
            if (visited.Contains(pluginId))
                return;

            if (visiting.Contains(pluginId))
            {
                throw new InvalidOperationException($"Circular dependency detected for plugin '{pluginId}'");
            }

            visiting.Add(pluginId);

            if (plugins.TryGetValue(pluginId, out var loadedPlugin))
            {
                foreach (var dependencyId in loadedPlugin.Instance.Metadata.Dependencies)
                {
                    if (plugins.ContainsKey(dependencyId))
                    {
                        Visit(dependencyId, visited, visiting, sorted);
                    }
                    else
                    {
                        context.LogWarning($"Plugin '{pluginId}' depends on '{dependencyId}' which is not loaded");
                    }
                }
            }

            visiting.Remove(pluginId);
            visited.Add(pluginId);
            sorted.Add(pluginId);
        }

        /// <summary>
        /// Gets statistics about loaded plugins.
        /// </summary>
        public Dictionary<string, object> GetStatistics()
        {
            var stats = new Dictionary<string, object>
            {
                ["TotalPlugins"] = plugins.Count,
                ["ActivePlugins"] = plugins.Values.Count(p => p.State == PluginState.Active),
                ["ErrorPlugins"] = plugins.Values.Count(p => p.State == PluginState.Error),
                ["DisabledPlugins"] = plugins.Values.Count(p => !p.IsEnabled)
            };

            return stats;
        }
    }
}
