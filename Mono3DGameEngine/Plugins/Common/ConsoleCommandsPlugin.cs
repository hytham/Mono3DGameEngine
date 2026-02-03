using Mono3DGameEngine.Plugins;
using System;
using System.Collections.Generic;

namespace Mono3DGameEngine.Plugins.Common
{
    /// <summary>
    /// Plugin for custom console commands.
    /// </summary>
    [Plugin("console-commands", "Console Commands")]
    public class ConsoleCommandsPlugin : Plugin
    {
        private Dictionary<string, Action<string[]>> commands;

        protected override PluginMetadata CreateMetadata()
        {
            return new PluginMetadata
            {
                Id = "console-commands",
                Name = "Console Commands",
                Version = new Version(1, 0, 0),
                Author = "Engine Developer",
                Description = "Adds in-game console with custom commands",
                MinEngineVersion = new Version(1, 0, 0),
                Tags = { "Debug", "Console", "Commands" }
            };
        }

        public override void OnLoad(PluginContext context)
        {
            context.LogInfo("Console Commands plugin loading...");
            commands = new Dictionary<string, Action<string[]>>();
            
            // Register built-in commands
            RegisterCommand("help", HelpCommand);
            RegisterCommand("clear", ClearCommand);
            RegisterCommand("plugins", PluginsCommand);
            
            context.RegisterService("ConsoleCommands", this);
        }

        public override void OnInitialize(PluginContext context)
        {
            context.LogInfo("Console Commands initialized");
        }

        public void RegisterCommand(string name, Action<string[]> handler)
        {
            commands[name.ToLower()] = handler;
        }

        public void ExecuteCommand(string commandLine)
        {
            if (string.IsNullOrWhiteSpace(commandLine))
                return;

            var parts = commandLine.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
                return;

            var commandName = parts[0].ToLower();
            var args = parts.Length > 1 ? parts[1..] : Array.Empty<string>();

            if (commands.TryGetValue(commandName, out var handler))
            {
                handler(args);
            }
            else
            {
                Console.WriteLine($"Unknown command: {commandName}");
            }
        }

        private void HelpCommand(string[] args)
        {
            Console.WriteLine("Available commands:");
            foreach (var cmd in commands.Keys)
            {
                Console.WriteLine($"  - {cmd}");
            }
        }

        private void ClearCommand(string[] args)
        {
            Console.Clear();
        }

        private void PluginsCommand(string[] args)
        {
            Console.WriteLine("This would list all loaded plugins");
        }

        public override void OnUnload(PluginContext context)
        {
            context.UnregisterService("ConsoleCommands");
            context.LogInfo("Console Commands unloaded");
        }
    }
}
