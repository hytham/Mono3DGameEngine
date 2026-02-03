using Mono3DGameEngine.Plugins;
using System;

namespace Mono3DGameEngine.Plugins.Common
{
    /// <summary>
    /// Plugin that adds FPS counter functionality.
    /// </summary>
    [Plugin("fps-counter", "FPS Counter")]
    public class FPSCounterPlugin : Plugin
    {
        private int frameCount;
        private float elapsedTime;
        private float fps;
        private float updateInterval = 0.5f; // Update FPS every 0.5 seconds

        protected override PluginMetadata CreateMetadata()
        {
            return new PluginMetadata
            {
                Id = "fps-counter",
                Name = "FPS Counter",
                Version = new Version(1, 0, 0),
                Author = "Engine Developer",
                Description = "Displays frames per second in real-time",
                MinEngineVersion = new Version(1, 0, 0),
                Tags = { "Debug", "Performance", "UI" }
            };
        }

        public override void OnLoad(PluginContext context)
        {
            context.LogInfo("FPS Counter plugin loading...");
            
            // Register FPS service
            context.RegisterService("FPSCounter", this);
        }

        public override void OnInitialize(PluginContext context)
        {
            context.LogInfo("FPS Counter initialized");
            frameCount = 0;
            elapsedTime = 0f;
            fps = 0f;
        }

        public override void OnUpdate(PluginContext context, float deltaTime)
        {
            frameCount++;
            elapsedTime += deltaTime;

            if (elapsedTime >= updateInterval)
            {
                fps = frameCount / elapsedTime;
                context.SetSharedData("CurrentFPS", fps);
                
                frameCount = 0;
                elapsedTime = 0f;
            }
        }

        public override void OnUnload(PluginContext context)
        {
            context.UnregisterService("FPSCounter");
            context.LogInfo("FPS Counter unloaded");
        }

        public float GetCurrentFPS() => fps;
    }
}
