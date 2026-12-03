using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MoonSharp.Interpreter;

namespace Mono3DGameEngine.Scripting.Lua
{
    /// <summary>
    /// Simplified Lua script interpreter (standalone implementation).
    /// For production use, consider integrating NLua or MoonSharp.
    /// </summary>
    public class LuaScript
    {
        private string scriptPath;
        private string scriptContent;
        private Dictionary<string, object> globals;
        private Dictionary<string, Func<object[], object>> functions;
        private Script scriptEngine;
        private bool isLoaded;

        public string ScriptPath => scriptPath;
        public bool IsLoaded => isLoaded;

        public LuaScript(string path = null)
        {
            scriptPath = path;
            globals = new Dictionary<string, object>();
            functions = new Dictionary<string, Func<object[], object>>();
            scriptEngine = new Script();

            InitializeStandardLibrary();
        }

        private void InitializeStandardLibrary()
        {
            // Math functions
            RegisterFunction("math_sin", args => Math.Sin(Convert.ToDouble(args[0])));
            RegisterFunction("math_cos", args => Math.Cos(Convert.ToDouble(args[0])));
            RegisterFunction("math_sqrt", args => Math.Sqrt(Convert.ToDouble(args[0])));
            RegisterFunction("math_abs", args => Math.Abs(Convert.ToDouble(args[0])));
            RegisterFunction("math_floor", args => Math.Floor(Convert.ToDouble(args[0])));
            RegisterFunction("math_ceil", args => Math.Ceiling(Convert.ToDouble(args[0])));
            RegisterFunction("math_random", args => new Random().NextDouble());

            // Print function
            RegisterFunction("print", args =>
            {
                Console.WriteLine(string.Join(" ", args));
                return null;
            });
        }

        public void LoadFromFile(string path)
        {
            if (!File.Exists(path))
                throw new FileNotFoundException($"Lua script not found: {path}");

            scriptPath = path;
            scriptContent = File.ReadAllText(path);
            isLoaded = true;
        }

        public void LoadFromString(string content)
        {
            scriptContent = content;
            isLoaded = true;
        }

        public void RegisterFunction(string name, Func<object[], object> function)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Lua function name cannot be empty.", nameof(name));
            if (function == null)
                throw new ArgumentNullException(nameof(function));

            functions[name] = function;
            scriptEngine.Globals[name] = (Func<ScriptExecutionContext, CallbackArguments, DynValue>)((context, callbackArgs) =>
            {
                object[] callbackValues = callbackArgs.GetArray().Select(value => value?.ToObject()).ToArray();
                object result = function(callbackValues);
                return result == null ? DynValue.Nil : DynValue.FromObject(scriptEngine, result);
            });
        }

        public void SetGlobal(string name, object value)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Lua global name cannot be empty.", nameof(name));

            globals[name] = value;
            scriptEngine.Globals[name] = value == null ? DynValue.Nil : DynValue.FromObject(scriptEngine, value);
        }

        public object GetGlobal(string name)
        {
            DynValue value = scriptEngine.Globals.Get(name);
            if (value == null || value.Type == DataType.Nil)
                return globals.TryGetValue(name, out object cached) ? cached : null;

            object result = value.ToObject();
            globals[name] = result;
            return result;
        }

        public object CallFunction(string functionName, params object[] args)
        {
            if (string.IsNullOrWhiteSpace(functionName))
                throw new ArgumentException("Lua function name cannot be empty.", nameof(functionName));

            DynValue function = scriptEngine.Globals.Get(functionName);
            if (function == null || function.Type == DataType.Nil)
                return null;

            if (function.Type != DataType.Function)
                throw new InvalidOperationException($"Lua global '{functionName}' is not callable.");

            DynValue[] values = (args ?? Array.Empty<object>())
                .Select(arg => arg == null ? DynValue.Nil : DynValue.FromObject(scriptEngine, arg))
                .ToArray();
            DynValue result = scriptEngine.Call(function, values);
            return result == null || result.Type == DataType.Nil ? null : result.ToObject();
        }

        /// <summary>
        /// Executes the loaded Lua chunk through MoonSharp.
        /// </summary>
        public void Execute()
        {
            if (!isLoaded)
                throw new InvalidOperationException("No script loaded");
            if (scriptContent == null)
                throw new InvalidOperationException("Lua script content is empty.");

            scriptEngine.DoString(scriptContent, null, scriptPath ?? "inline");
        }

        public void Reload()
        {
            if (!string.IsNullOrEmpty(scriptPath))
            {
                LoadFromFile(scriptPath);
                Execute();
            }
            else if (isLoaded)
            {
                Execute();
            }
        }
    }

    /// <summary>
    /// Manages lifecycle of a Lua script component.
    /// </summary>
    public class LuaScriptComponent
    {
        private LuaScript script;
        private bool isInitialized;
        private bool isEnabled;

        public LuaScript Script => script;
        public bool IsEnabled
        {
            get => isEnabled;
            set => isEnabled = value;
        }

        public object Owner { get; set; }

        public LuaScriptComponent(string scriptPath = null, object owner = null)
        {
            script = new LuaScript(scriptPath);
            Owner = owner;
            isEnabled = true;

            if (!string.IsNullOrEmpty(scriptPath))
            {
                script.LoadFromFile(scriptPath);
            }
        }

        public void Initialize()
        {
            if (isInitialized) return;

            // Set up environment
            script.SetGlobal("self", Owner);
            
            // Call Init function if it exists
            CallScriptFunction("Init");
            
            isInitialized = true;
        }

        public void Update(float deltaTime)
        {
            if (!isEnabled || !isInitialized) return;

            script.SetGlobal("deltaTime", deltaTime);
            CallScriptFunction("Update", deltaTime);
        }

        public void Destroy()
        {
            CallScriptFunction("OnDestroy");
            isInitialized = false;
        }

        public object CallScriptFunction(string functionName, params object[] args)
        {
            return script.CallFunction(functionName, args);
        }

        public void SetVariable(string name, object value)
        {
            script.SetGlobal(name, value);
        }

        public object GetVariable(string name)
        {
            return script.GetGlobal(name);
        }

        public void ReloadScript()
        {
            script.Reload();
            isInitialized = false;
            Initialize();
        }
    }

    /// <summary>
    /// Helper class for creating Lua API bindings to engine features.
    /// </summary>
    public static class LuaEngineAPI
    {
        /// <summary>
        /// Registers common engine functions with a Lua script.
        /// </summary>
        public static void RegisterEngineAPI(LuaScript script, object gameObject = null)
        {
            // Vector3 operations
            script.RegisterFunction("Vector3_New", args =>
            {
                float x = Convert.ToSingle(args.Length > 0 ? args[0] : 0);
                float y = Convert.ToSingle(args.Length > 1 ? args[1] : 0);
                float z = Convert.ToSingle(args.Length > 2 ? args[2] : 0);
                return new Microsoft.Xna.Framework.Vector3(x, y, z);
            });

            script.RegisterFunction("Vector3_Length", args =>
            {
                if (args[0] is Microsoft.Xna.Framework.Vector3 vec)
                    return vec.Length();
                return 0f;
            });

            script.RegisterFunction("Vector3_Normalize", args =>
            {
                if (args[0] is Microsoft.Xna.Framework.Vector3 vec)
                {
                    vec.Normalize();
                    return vec;
                }
                return args[0];
            });

            // Time functions
            script.RegisterFunction("GetTime", args => 
                DateTime.Now.Ticks / TimeSpan.TicksPerSecond);

            // Logging
            script.RegisterFunction("LogInfo", args =>
            {
                Console.WriteLine($"[Lua Info] {string.Join(" ", args)}");
                return null;
            });

            script.RegisterFunction("LogWarning", args =>
            {
                Console.WriteLine($"[Lua Warning] {string.Join(" ", args)}");
                return null;
            });

            script.RegisterFunction("LogError", args =>
            {
                Console.WriteLine($"[Lua Error] {string.Join(" ", args)}");
                return null;
            });

            // Random functions
            var random = new Random();
            script.RegisterFunction("RandomFloat", args =>
            {
                float min = args.Length > 0 ? Convert.ToSingle(args[0]) : 0f;
                float max = args.Length > 1 ? Convert.ToSingle(args[1]) : 1f;
                return min + (float)random.NextDouble() * (max - min);
            });

            script.RegisterFunction("RandomInt", args =>
            {
                int min = args.Length > 0 ? Convert.ToInt32(args[0]) : 0;
                int max = args.Length > 1 ? Convert.ToInt32(args[1]) : 100;
                return random.Next(min, max);
            });
        }
    }
}
