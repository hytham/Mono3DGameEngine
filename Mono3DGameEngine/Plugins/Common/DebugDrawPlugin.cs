using Mono3DGameEngine.Plugins;
using Microsoft.Xna.Framework;
using System;

namespace Mono3DGameEngine.Plugins.Common
{
    /// <summary>
    /// Plugin for debug drawing utilities.
    /// </summary>
    [Plugin("debug-draw", "Debug Drawing")]
    public class DebugDrawPlugin : Plugin
    {
        private bool isEnabled = true;

        protected override PluginMetadata CreateMetadata()
        {
            return new PluginMetadata
            {
                Id = "debug-draw",
                Name = "Debug Drawing",
                Version = new Version(1, 0, 0),
                Author = "Engine Developer",
                Description = "Provides debug drawing utilities for lines, boxes, spheres, etc.",
                MinEngineVersion = new Version(1, 0, 0),
                Tags = { "Debug", "Rendering", "Utilities" }
            };
        }

        public override void OnLoad(PluginContext context)
        {
            context.LogInfo("Debug Draw plugin loading...");
            context.RegisterService("DebugDraw", this);
        }

        public override void OnInitialize(PluginContext context)
        {
            context.LogInfo("Debug Draw initialized");
            
            // Subscribe to events
            context.Subscribe(OnPluginEvent);
        }

        private void OnPluginEvent(PluginEvent evt)
        {
            if (evt.EventType == PluginEventTypes.ConfigChanged)
            {
                // React to configuration changes
                var enabled = evt.GetData<bool?>("DebugDrawEnabled");
                if (enabled.HasValue)
                {
                    isEnabled = enabled.Value;
                }
            }
        }

        public override void OnUpdate(PluginContext context, float deltaTime)
        {
            if (!isEnabled) return;
            
            // Debug drawing would happen here
            // This is where you'd collect and render debug primitives
        }

        public override void OnUnload(PluginContext context)
        {
            context.UnregisterService("DebugDraw");
            context.LogInfo("Debug Draw unloaded");
        }

        public void DrawLine(Vector3 start, Vector3 end, Color color)
        {
            // Implementation would draw a line
            Console.WriteLine($"Drawing line from {start} to {end}");
        }

        public void DrawBox(BoundingBox box, Color color)
        {
            // Implementation would draw a wireframe box
            Console.WriteLine($"Drawing box: {box.Min} to {box.Max}");
        }
    }
}
