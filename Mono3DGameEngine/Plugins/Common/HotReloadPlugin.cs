using Mono3DGameEngine.Plugins;
using System;
using System.IO;

namespace Mono3DGameEngine.Plugins.Common
{
    /// <summary>
    /// Plugin for asset hot-reloading.
    /// </summary>
    [Plugin("hot-reload", "Hot Reload")]
    public class HotReloadPlugin : Plugin
    {
        private FileSystemWatcher watcher;
        private string watchDirectory = "Content";

        protected override PluginMetadata CreateMetadata()
        {
            return new PluginMetadata
            {
                Id = "hot-reload",
                Name = "Hot Reload",
                Version = new Version(1, 0, 0),
                Author = "Engine Developer",
                Description = "Automatically reloads assets when files change",
                MinEngineVersion = new Version(1, 0, 0),
                Tags = { "Development", "Assets", "Productivity" }
            };
        }

        public override void OnLoad(PluginContext context)
        {
            context.LogInfo("Hot Reload plugin loading...");
        }

        public override void OnInitialize(PluginContext context)
        {
            if (Directory.Exists(watchDirectory))
            {
                watcher = new FileSystemWatcher(watchDirectory);
                watcher.NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName;
                watcher.Changed += (s, e) => OnFileChanged(context, e);
                watcher.Created += (s, e) => OnFileChanged(context, e);
                watcher.EnableRaisingEvents = true;

                context.LogInfo($"Hot Reload monitoring: {watchDirectory}");
            }
            else
            {
                context.LogWarning($"Watch directory not found: {watchDirectory}");
            }
        }

        private void OnFileChanged(PluginContext context, FileSystemEventArgs e)
        {
            context.LogInfo($"File changed: {e.Name}");
            
            // Broadcast asset reload event
            var reloadEvent = new PluginEvent("AssetReload", Metadata.Id);
            reloadEvent.SetData("FilePath", e.FullPath);
            reloadEvent.SetData("FileName", e.Name);
            context.BroadcastEvent(reloadEvent);
        }

        public override void OnUnload(PluginContext context)
        {
            watcher?.Dispose();
            context.LogInfo("Hot Reload unloaded");
        }
    }
}
