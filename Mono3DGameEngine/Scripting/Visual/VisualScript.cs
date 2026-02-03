using System;
using System.Collections.Generic;
using System.Linq;

namespace Mono3DGameEngine.Scripting.Visual
{
    /// <summary>
    /// Represents a visual script graph containing nodes and their connections.
    /// </summary>
    public class VisualScript
    {
        public string Name { get; set; }
        public List<ScriptNode> Nodes { get; private set; }
        public Dictionary<string, object> DefaultVariables { get; private set; }

        public VisualScript(string name = "Untitled Script")
        {
            Name = name;
            Nodes = new List<ScriptNode>();
            DefaultVariables = new Dictionary<string, object>();
        }

        public T AddNode<T>() where T : ScriptNode, new()
        {
            var node = new T();
            Nodes.Add(node);
            return node;
        }

        public void AddNode(ScriptNode node)
        {
            if (!Nodes.Contains(node))
                Nodes.Add(node);
        }

        public void RemoveNode(ScriptNode node)
        {
            // Disconnect all pins
            foreach (var pin in node.InputPins.Values)
                pin.Disconnect();
            foreach (var pin in node.OutputPins.Values)
                pin.Disconnect();

            Nodes.Remove(node);
        }

        public void Connect(ScriptNode sourceNode, string sourcePin, ScriptNode targetNode, string targetPin)
        {
            if (!sourceNode.OutputPins.TryGetValue(sourcePin, out var source))
                throw new ArgumentException($"Source pin '{sourcePin}' not found");
            if (!targetNode.InputPins.TryGetValue(targetPin, out var target))
                throw new ArgumentException($"Target pin '{targetPin}' not found");

            source.Connect(target);
        }

        public void Disconnect(ScriptNode node, string pinName)
        {
            if (node.InputPins.TryGetValue(pinName, out var inputPin))
                inputPin.Disconnect();
            if (node.OutputPins.TryGetValue(pinName, out var outputPin))
                outputPin.Disconnect();
        }

        public IEnumerable<T> GetNodesOfType<T>() where T : ScriptNode
        {
            return Nodes.OfType<T>();
        }

        public void SetDefaultVariable(string name, object value)
        {
            DefaultVariables[name] = value;
        }

        public void Clear()
        {
            foreach (var node in Nodes)
            {
                foreach (var pin in node.InputPins.Values)
                    pin.Disconnect();
                foreach (var pin in node.OutputPins.Values)
                    pin.Disconnect();
            }
            Nodes.Clear();
        }
    }

    /// <summary>
    /// Executes visual scripts.
    /// </summary>
    public class VisualScriptExecutor
    {
        private VisualScript script;
        private ScriptExecutionContext context;
        private Dictionary<string, List<ScriptNode>> eventNodes;
        private bool isRunning;

        public VisualScript Script => script;
        public ScriptExecutionContext Context => context;
        public bool IsRunning => isRunning;

        public VisualScriptExecutor(VisualScript script, object owner = null)
        {
            this.script = script ?? throw new ArgumentNullException(nameof(script));
            this.context = new ScriptExecutionContext { Owner = owner };
            this.eventNodes = new Dictionary<string, List<ScriptNode>>();
            
            Initialize();
        }

        private void Initialize()
        {
            // Register all nodes with context
            foreach (var node in script.Nodes)
            {
                context.RegisterNode(node);
            }

            // Initialize default variables
            foreach (var kvp in script.DefaultVariables)
            {
                context.SetVariable(kvp.Key, kvp.Value);
            }

            // Categorize event nodes
            eventNodes.Clear();
            foreach (var node in script.Nodes)
            {
                if (node is OnStartNode)
                {
                    if (!eventNodes.ContainsKey("Start"))
                        eventNodes["Start"] = new List<ScriptNode>();
                    eventNodes["Start"].Add(node);
                }
                else if (node is OnUpdateNode)
                {
                    if (!eventNodes.ContainsKey("Update"))
                        eventNodes["Update"] = new List<ScriptNode>();
                    eventNodes["Update"].Add(node);
                }
            }
        }

        public void Start()
        {
            isRunning = true;
            TriggerEvent("Start");
        }

        public void Update(float deltaTime)
        {
            if (!isRunning) return;

            context.SetVariable("DeltaTime", deltaTime);
            TriggerEvent("Update");
        }

        public void Stop()
        {
            isRunning = false;
        }

        public void TriggerEvent(string eventName)
        {
            if (!eventNodes.TryGetValue(eventName, out var nodes))
                return;

            foreach (var node in nodes)
            {
                ExecuteFromNode(node);
            }
        }

        private void ExecuteFromNode(ScriptNode startNode, NodePin entryPin = null)
        {
            var currentNode = startNode;
            var currentPin = entryPin;

            int maxIterations = 10000; // Safety limit
            int iterations = 0;

            while (currentNode != null && iterations < maxIterations)
            {
                iterations++;

                // Execute the node
                NodePin nextPin = currentNode.Execute(context, currentPin);

                if (nextPin == null)
                    break; // No more execution flow

                // Find the connected node
                if (nextPin.ConnectedTo != null)
                {
                    currentPin = nextPin.ConnectedTo;
                    currentNode = FindNodeWithPin(currentPin);
                }
                else
                {
                    break; // No connection, end execution
                }
            }

            if (iterations >= maxIterations)
            {
                Console.WriteLine($"Warning: Script execution hit iteration limit in {script.Name}");
            }
        }

        private ScriptNode FindNodeWithPin(NodePin pin)
        {
            foreach (var node in script.Nodes)
            {
                if (node.InputPins.Values.Contains(pin))
                    return node;
            }
            return null;
        }

        public void Reset()
        {
            context.Clear();
            Initialize();
        }
    }
}
