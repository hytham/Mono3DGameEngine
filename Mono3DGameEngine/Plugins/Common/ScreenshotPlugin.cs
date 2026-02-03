using Mono3DGameEngine.Plugins;
using System;
using System.IO;

namespace Mono3DGameEngine.Plugins.Common
{
    /// <summary>
    /// Plugin for screenshot functionality.
    /// </summary>
    [Plugin("screenshot", "Screenshot Tool")]
    public class ScreenshotPlugin : Plugin
    {
        private string screenshotDirectory = "Screenshots";
        private int screenshotCounter = 0;

        protected override PluginMetadata CreateMetadata()
        {
            return new PluginMetadata
            {
                Id = "screenshot",
                Name = "Screenshot Tool",
                Version = new Version(1, 0, 0),
                Author = "Engine Developer",
                Description = "Capture screenshots of the game",
                MinEngineVersion = new Version(1, 0, 0),
                Tags = { "Utilities", "IO" }
            };
        }

        public override void OnLoad(PluginContext context)
        {
            context.LogInfo("Screenshot plugin loading...");
            
            // Create screenshot directory if it doesn't exist
            if (!Directory.Exists(screenshotDirectory))
            {
                Directory.CreateDirectory(screenshotDirectory);
            }

            context.RegisterService("Screenshot", this);
        }

        public override void OnInitialize(PluginContext context)
        {
            context.LogInfo("Screenshot plugin initialized");
        }

        public void CaptureScreenshot(string filename = null)
        {
            if (string.IsNullOrEmpty(filename))
            {
                filename = $"screenshot_{DateTime.Now:yyyyMMdd_HHmmss}_{screenshotCounter++}.png";
            }

            string fullPath = Path.Combine(screenshotDirectory, filename);
            
            // Actual screenshot capture would happen here
            Console.WriteLine($"Screenshot saved to: {fullPath}");
        }

        public override void OnUnload(PluginContext context)
        {
            context.UnregisterService("Screenshot");
            context.LogInfo("Screenshot plugin unloaded");
        }
    }
}
