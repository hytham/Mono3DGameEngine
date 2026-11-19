using Microsoft.Xna.Framework;
using Mono3DGameEngine.Plugins;
using Mono3DGameEngine.Plugins.Common;
using System;

namespace Mono3DGameEngine.Examples
{
    /// <summary>
    /// Example showing how to integrate the plugin system into your game.
    /// </summary>
    public class PluginSystemExample : Microsoft.Xna.Framework.Game
    {
        private GraphicsDeviceManager graphics;
        private PluginManager pluginManager;

        public PluginSystemExample()
        {
            graphics = new GraphicsDeviceManager(this);
            Content.RootDirectory = "Content";
        }

        protected override void Initialize()
        {
            base.Initialize();

            // Create plugin manager
            pluginManager = new PluginManager();

            // Example 1: Load specific plugins manually
            LoadPluginsManually();

            // Example 2: Discover and load plugins from directory
            // LoadPluginsFromDirectory();

            // Initialize all loaded plugins
            pluginManager.InitializePlugins();

            // Example 3: Access plugin services
            UsePluginServices();

            // Example 4: Send events to plugins
            SendEventsToPlugins();
        }

        private void LoadPluginsManually()
        {
            Console.WriteLine("=== Loading Plugins Manually ===");

            // Load built-in example plugins
            pluginManager.LoadPlugin(new FPSCounterPlugin());
            pluginManager.LoadPlugin(new DebugDrawPlugin());
            pluginManager.LoadPlugin(new ScreenshotPlugin());
            
            // Performance Monitor depends on FPS Counter - will be initialized in correct order
            pluginManager.LoadPlugin(new PerformanceMonitorPlugin());
            
            pluginManager.LoadPlugin(new HotReloadPlugin());
            pluginManager.LoadPlugin(new ConsoleCommandsPlugin());

            Console.WriteLine($"Loaded {pluginManager.Plugins.Count} plugins");
        }

        private void LoadPluginsFromDirectory()
        {
            Console.WriteLine("=== Discovering Plugins from Directory ===");

            // Scan a directory for plugin assemblies
            string pluginDirectory = "Plugins";
            pluginManager.AddPluginDirectory(pluginDirectory);
            pluginManager.DiscoverAndLoadPlugins();

            Console.WriteLine($"Discovered and loaded {pluginManager.Plugins.Count} plugins");
        }

        private void UsePluginServices()
        {
            Console.WriteLine("\n=== Using Plugin Services ===");

            // Get FPS Counter service
            var fpsCounter = pluginManager.GetPlugin("fps-counter");
            if (fpsCounter != null)
            {
                Console.WriteLine($"FPS Counter plugin: {fpsCounter.Metadata.Name} v{fpsCounter.Metadata.Version}");
                Console.WriteLine($"State: {pluginManager.Plugins["fps-counter"].State}");
            }

            // Get Debug Draw service
            var debugDraw = pluginManager.GetPlugin("debug-draw");
            if (debugDraw is DebugDrawPlugin drawPlugin)
            {
                // Use the debug draw functionality
                drawPlugin.DrawLine(Vector3.Zero, Vector3.Up, Color.Red);
                drawPlugin.DrawBox(new BoundingBox(Vector3.Zero, Vector3.One), Color.Green);
            }

            // Get Screenshot service
            var screenshot = pluginManager.GetPlugin("screenshot");
            if (screenshot is ScreenshotPlugin screenshotPlugin)
            {
                // Capture a screenshot
                screenshotPlugin.CaptureScreenshot("example_screenshot.png");
            }

            // Get Console Commands service
            var console = pluginManager.GetPlugin("console-commands");
            if (console is ConsoleCommandsPlugin consolePlugin)
            {
                // Execute a command
                consolePlugin.ExecuteCommand("help");
                consolePlugin.ExecuteCommand("plugins");
            }
        }

        private void SendEventsToPlugins()
        {
            Console.WriteLine("\n=== Sending Events to Plugins ===");

            // Create a custom event
            var customEvent = new PluginEvent("GameStarted", "game");
            customEvent.SetData("PlayerName", "TestPlayer");
            customEvent.SetData("Difficulty", "Normal");
            
            // All plugins will receive this event if they subscribed
            // (Events would be sent through the plugin context in a real scenario)
            Console.WriteLine("Custom event created: GameStarted");
        }

        protected override void Update(GameTime gameTime)
        {
            float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;

            // Update all plugins every frame
            pluginManager.UpdatePlugins(deltaTime);

            // Example: Check current FPS from shared data
            var fpsPlugin = pluginManager.GetPlugin("fps-counter");
            if (fpsPlugin is FPSCounterPlugin fpsCounter)
            {
                float currentFPS = fpsCounter.GetCurrentFPS();
                // Use FPS value (e.g., display on screen)
            }

            base.Update(gameTime);
        }

        protected override void Draw(GameTime gameTime)
        {
            GraphicsDevice.Clear(Color.CornflowerBlue);

            // Your rendering code here

            base.Draw(gameTime);
        }

        protected override void UnloadContent()
        {
            // Unload all plugins when game exits
            Console.WriteLine("\n=== Unloading Plugins ===");
            pluginManager.UnloadAllPlugins();
            Console.WriteLine("All plugins unloaded");

            base.UnloadContent();
        }

        // Example: Enable/Disable plugins at runtime
        public void TogglePlugin(string pluginId)
        {
            if (!pluginManager.Plugins.TryGetValue(pluginId, out var plugin))
            {
                Console.WriteLine($"Plugin '{pluginId}' not found");
                return;
            }

            if (plugin.IsEnabled)
            {
                pluginManager.DisablePlugin(pluginId);
                Console.WriteLine($"Disabled plugin: {plugin.Instance.Metadata.Name}");
            }
            else
            {
                pluginManager.EnablePlugin(pluginId);
                Console.WriteLine($"Enabled plugin: {plugin.Instance.Metadata.Name}");
            }
        }

        // Example: Reload a plugin (hot reload)
        public void ReloadPlugin(string pluginId)
        {
            if (pluginManager.IsPluginLoaded(pluginId))
            {
                pluginManager.ReloadPlugin(pluginId);
                Console.WriteLine($"Reload requested for plugin: {pluginId}");
            }
            else
            {
                Console.WriteLine($"Failed to reload plugin: {pluginId}");
            }
        }

        // Example: Get plugin statistics
        public void PrintPluginStatistics()
        {
            Console.WriteLine("\n=== Plugin Statistics ===");
            Console.WriteLine($"Total Plugins: {pluginManager.Plugins.Count}");

            foreach (var plugin in pluginManager.Plugins.Values)
            {
                var metadata = plugin.Instance.Metadata;
                Console.WriteLine($"\n{metadata.Name} ({metadata.Id})");
                Console.WriteLine($"  Version: {metadata.Version}");
                Console.WriteLine($"  Author: {metadata.Author}");
                Console.WriteLine($"  State: {plugin.State}");
                Console.WriteLine($"  Priority: {plugin.Priority}");
                
                if (metadata.Dependencies.Count > 0)
                {
                    Console.WriteLine($"  Dependencies: {string.Join(", ", metadata.Dependencies)}");
                }
                
                if (metadata.Tags.Count > 0)
                {
                    Console.WriteLine($"  Tags: {string.Join(", ", metadata.Tags)}");
                }
            }
        }
    }

    /// <summary>
    /// Example of creating a custom plugin for your specific game.
    /// </summary>
    [Plugin("game-analytics", "Game Analytics")]
    public class GameAnalyticsPlugin : Plugin
    {
        private int playerDeaths;
        private int enemiesKilled;
        private float totalPlayTime;

        protected override PluginMetadata CreateMetadata()
        {
            return new PluginMetadata
            {
                Id = "game-analytics",
                Name = "Game Analytics",
                Version = new Version(1, 0, 0),
                Author = "Game Developer",
                Description = "Tracks player statistics and game analytics",
                MinEngineVersion = new Version(1, 0, 0),
                Tags = { "Analytics", "Statistics", "Gameplay" }
            };
        }

        public override void OnLoad(PluginContext context)
        {
            context.LogInfo("Game Analytics plugin loading...");
            context.RegisterService("Analytics", this);
        }

        public override void OnInitialize(PluginContext context)
        {
            // Subscribe to game events
            context.Subscribe(OnGameEvent);
            
            // Load saved statistics
            LoadStatistics(context);
            
            context.LogInfo("Game Analytics initialized");
        }

        private void OnGameEvent(PluginEvent evt)
        {
            switch (evt.EventType)
            {
                case "PlayerDied":
                    playerDeaths++;
                    break;
                    
                case "EnemyKilled":
                    enemiesKilled++;
                    break;
                    
                case "SaveRequested":
                    SaveStatistics();
                    break;
            }
        }

        public override void OnUpdate(PluginContext context, float deltaTime)
        {
            totalPlayTime += deltaTime;
        }

        private void LoadStatistics(PluginContext context)
        {
            var savedStats = context.GetSharedData<GameStats>("SavedStats");
            if (savedStats != null)
            {
                playerDeaths = savedStats.PlayerDeaths;
                enemiesKilled = savedStats.EnemiesKilled;
                totalPlayTime = savedStats.TotalPlayTime;
            }
        }

        private void SaveStatistics()
        {
            // Save statistics to file or database
            Console.WriteLine($"Saving stats: Deaths={playerDeaths}, Kills={enemiesKilled}, Time={totalPlayTime:F2}s");
        }

        public override void OnUnload(PluginContext context)
        {
            SaveStatistics();
            context.UnregisterService("Analytics");
            context.LogInfo("Game Analytics unloaded");
        }

        public void PrintStatistics()
        {
            Console.WriteLine("\n=== Game Statistics ===");
            Console.WriteLine($"Player Deaths: {playerDeaths}");
            Console.WriteLine($"Enemies Killed: {enemiesKilled}");
            Console.WriteLine($"Total Play Time: {totalPlayTime:F2} seconds");
            
            if (playerDeaths > 0)
            {
                float kdr = (float)enemiesKilled / playerDeaths;
                Console.WriteLine($"Kill/Death Ratio: {kdr:F2}");
            }
        }
    }

    public class GameStats
    {
        public int PlayerDeaths { get; set; }
        public int EnemiesKilled { get; set; }
        public float TotalPlayTime { get; set; }
    }
}
