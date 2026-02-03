using Mono3DGameEngine.Plugins;
using System;

namespace Mono3DGameEngine.Plugins.Common
{
    /// <summary>
    /// Plugin that depends on FPS Counter to monitor performance.
    /// </summary>
    [Plugin("performance-monitor", "Performance Monitor")]
    public class PerformanceMonitorPlugin : Plugin
    {
        private FPSCounterPlugin fpsCounter;

        protected override PluginMetadata CreateMetadata()
        {
            return new PluginMetadata
            {
                Id = "performance-monitor",
                Name = "Performance Monitor",
                Version = new Version(1, 0, 0),
                Author = "Engine Developer",
                Description = "Monitors game performance metrics",
                MinEngineVersion = new Version(1, 0, 0),
                Dependencies = { "fps-counter" }, // Depends on FPS Counter
                Tags = { "Debug", "Performance" }
            };
        }

        public override void OnLoad(PluginContext context)
        {
            context.LogInfo("Performance Monitor plugin loading...");
        }

        public override void OnInitialize(PluginContext context)
        {
            // Get the FPS counter service
            fpsCounter = context.GetService<FPSCounterPlugin>("FPSCounter");
            
            if (fpsCounter == null)
            {
                context.LogWarning("FPS Counter plugin not found, some features will be disabled");
            }
            else
            {
                context.LogInfo("Performance Monitor initialized with FPS Counter");
            }
        }

        public override void OnUpdate(PluginContext context, float deltaTime)
        {
            if (fpsCounter != null)
            {
                float fps = fpsCounter.GetCurrentFPS();
                
                // Monitor FPS and log warnings if it drops
                if (fps < 30f && fps > 0f)
                {
                    context.LogWarning($"Low FPS detected: {fps:F1}");
                }
            }
        }

        public override void OnUnload(PluginContext context)
        {
            context.LogInfo("Performance Monitor unloaded");
        }
    }
}
