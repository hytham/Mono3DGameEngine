using Mono3DGameEngine.Scripting.Visual;
using Mono3DGameEngine.Scripting.Lua;
using System;
using System.Collections.Generic;

namespace Mono3DGameEngine.Scripting
{
    /// <summary>
    /// Manager for both visual and Lua scripts.
    /// </summary>
    public class ScriptManager
    {
        private List<VisualScriptExecutor> visualScripts;
        private List<LuaScriptComponent> luaScripts;
        private bool isInitialized;

        public IReadOnlyList<VisualScriptExecutor> VisualScripts => visualScripts;
        public IReadOnlyList<LuaScriptComponent> LuaScripts => luaScripts;

        public ScriptManager()
        {
            visualScripts = new List<VisualScriptExecutor>();
            luaScripts = new List<LuaScriptComponent>();
        }

        public void Initialize()
        {
            if (isInitialized) return;

            // Initialize all Lua scripts
            foreach (var luaScript in luaScripts)
            {
                luaScript.Initialize();
            }

            // Start all visual scripts
            foreach (var visualScript in visualScripts)
            {
                visualScript.Start();
            }

            isInitialized = true;
        }

        public void Update(float deltaTime)
        {
            // Update visual scripts
            foreach (var visualScript in visualScripts)
            {
                if (visualScript.IsRunning)
                {
                    visualScript.Update(deltaTime);
                }
            }

            // Update Lua scripts
            foreach (var luaScript in luaScripts)
            {
                if (luaScript.IsEnabled)
                {
                    luaScript.Update(deltaTime);
                }
            }
        }

        public VisualScriptExecutor AddVisualScript(VisualScript script, object owner = null)
        {
            var executor = new VisualScriptExecutor(script, owner);
            visualScripts.Add(executor);
            
            if (isInitialized)
            {
                executor.Start();
            }

            return executor;
        }

        public void RemoveVisualScript(VisualScriptExecutor executor)
        {
            executor.Stop();
            visualScripts.Remove(executor);
        }

        public LuaScriptComponent AddLuaScript(string scriptPath, object owner = null)
        {
            var luaScript = new LuaScriptComponent(scriptPath, owner);
            luaScripts.Add(luaScript);

            // Register engine API
            LuaEngineAPI.RegisterEngineAPI(luaScript.Script, owner);

            if (isInitialized)
            {
                luaScript.Initialize();
            }

            return luaScript;
        }

        public LuaScriptComponent AddLuaScriptFromString(string scriptContent, object owner = null)
        {
            var luaScript = new LuaScriptComponent(null, owner);
            luaScript.Script.LoadFromString(scriptContent);
            luaScripts.Add(luaScript);

            // Register engine API
            LuaEngineAPI.RegisterEngineAPI(luaScript.Script, owner);

            if (isInitialized)
            {
                luaScript.Initialize();
            }

            return luaScript;
        }

        public void RemoveLuaScript(LuaScriptComponent script)
        {
            script.Destroy();
            luaScripts.Remove(script);
        }

        public void ReloadAllLuaScripts()
        {
            foreach (var luaScript in luaScripts)
            {
                luaScript.ReloadScript();
            }
        }

        public void Clear()
        {
            foreach (var visualScript in visualScripts)
            {
                visualScript.Stop();
            }
            visualScripts.Clear();

            foreach (var luaScript in luaScripts)
            {
                luaScript.Destroy();
            }
            luaScripts.Clear();

            isInitialized = false;
        }
    }

    /// <summary>
    /// Attribute to mark methods that can be called from scripts.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method)]
    public class ScriptCallableAttribute : Attribute
    {
        public string Name { get; set; }

        public ScriptCallableAttribute(string name = null)
        {
            Name = name;
        }
    }

    /// <summary>
    /// Attribute to mark properties that can be accessed from scripts.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
    public class ScriptAccessibleAttribute : Attribute
    {
        public string Name { get; set; }
        public bool ReadOnly { get; set; }

        public ScriptAccessibleAttribute(string name = null, bool readOnly = false)
        {
            Name = name;
            ReadOnly = readOnly;
        }
    }
}
