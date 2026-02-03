using System;
using System.Collections.Generic;
using System.Linq;

namespace Mono3DGameEngine.Scripting.Visual
{
    /// <summary>
    /// Represents a pin on a node (input or output).
    /// </summary>
    public class NodePin
    {
        public string Name { get; set; }
        public Type DataType { get; set; }
        public bool IsExecutionPin { get; set; }
        public bool IsInput { get; set; }
        public object DefaultValue { get; set; }
        public NodePin ConnectedTo { get; set; }

        public NodePin(string name, Type dataType, bool isInput, bool isExecutionPin = false)
        {
            Name = name;
            DataType = dataType;
            IsInput = isInput;
            IsExecutionPin = isExecutionPin;
        }

        public void Connect(NodePin other)
        {
            if (IsInput == other.IsInput)
                throw new InvalidOperationException("Cannot connect two inputs or two outputs");
            
            if (!IsExecutionPin && DataType != other.DataType)
                throw new InvalidOperationException($"Type mismatch: {DataType} vs {other.DataType}");

            ConnectedTo = other;
            if (other.ConnectedTo != this)
                other.ConnectedTo = this;
        }

        public void Disconnect()
        {
            if (ConnectedTo != null)
            {
                var other = ConnectedTo;
                ConnectedTo = null;
                if (other.ConnectedTo == this)
                    other.Disconnect();
            }
        }
    }

    /// <summary>
    /// Base class for all visual script nodes.
    /// </summary>
    public abstract class ScriptNode
    {
        private static int nextId = 0;

        public int Id { get; private set; }
        public string Name { get; set; }
        public Dictionary<string, NodePin> InputPins { get; private set; }
        public Dictionary<string, NodePin> OutputPins { get; private set; }
        
        // For visual editor positioning
        public float PositionX { get; set; }
        public float PositionY { get; set; }

        protected ScriptNode(string name = null)
        {
            Id = nextId++;
            Name = name ?? GetType().Name;
            InputPins = new Dictionary<string, NodePin>();
            OutputPins = new Dictionary<string, NodePin>();
        }

        protected void AddExecutionInput(string name = "In")
        {
            InputPins[name] = new NodePin(name, typeof(void), true, true);
        }

        protected void AddExecutionOutput(string name = "Out")
        {
            OutputPins[name] = new NodePin(name, typeof(void), false, true);
        }

        protected void AddInput<T>(string name, T defaultValue = default)
        {
            var pin = new NodePin(name, typeof(T), true, false)
            {
                DefaultValue = defaultValue
            };
            InputPins[name] = pin;
        }

        protected void AddOutput<T>(string name)
        {
            OutputPins[name] = new NodePin(name, typeof(T), false, false);
        }

        /// <summary>
        /// Gets the value of an input pin.
        /// </summary>
        protected T GetInputValue<T>(string pinName, ScriptExecutionContext context)
        {
            if (!InputPins.TryGetValue(pinName, out var pin))
                return default;

            // If connected, get value from connected node
            if (pin.ConnectedTo != null)
            {
                var sourceNode = context.GetNodeForPin(pin.ConnectedTo);
                if (sourceNode != null)
                {
                    return sourceNode.GetOutputValue<T>(pin.ConnectedTo.Name, context);
                }
            }

            // Otherwise use default value
            if (pin.DefaultValue != null)
                return (T)pin.DefaultValue;

            return default;
        }

        /// <summary>
        /// Gets the value of an output pin.
        /// </summary>
        protected virtual T GetOutputValue<T>(string pinName, ScriptExecutionContext context)
        {
            return default;
        }

        /// <summary>
        /// Sets the value of an output pin.
        /// </summary>
        protected void SetOutputValue<T>(string pinName, T value, ScriptExecutionContext context)
        {
            context.SetPinValue(Id, pinName, value);
        }

        /// <summary>
        /// Executes this node.
        /// </summary>
        public abstract NodePin Execute(ScriptExecutionContext context, NodePin entryPin = null);
    }

    /// <summary>
    /// Execution context for running visual scripts.
    /// </summary>
    public class ScriptExecutionContext
    {
        private Dictionary<int, ScriptNode> nodes = new Dictionary<int, ScriptNode>();
        private Dictionary<string, object> variables = new Dictionary<string, object>();
        private Dictionary<string, object> pinValues = new Dictionary<string, object>();

        public object Owner { get; set; }

        public void RegisterNode(ScriptNode node)
        {
            nodes[node.Id] = node;
        }

        public ScriptNode GetNodeForPin(NodePin pin)
        {
            foreach (var node in nodes.Values)
            {
                if (node.OutputPins.Values.Contains(pin) || node.InputPins.Values.Contains(pin))
                    return node;
            }
            return null;
        }

        public void SetVariable(string name, object value)
        {
            variables[name] = value;
        }

        public T GetVariable<T>(string name)
        {
            if (variables.TryGetValue(name, out var value))
                return (T)value;
            return default;
        }

        public void SetPinValue(int nodeId, string pinName, object value)
        {
            pinValues[$"{nodeId}:{pinName}"] = value;
        }

        public T GetPinValue<T>(int nodeId, string pinName)
        {
            if (pinValues.TryGetValue($"{nodeId}:{pinName}", out var value))
                return (T)value;
            return default;
        }

        public void Clear()
        {
            pinValues.Clear();
        }
    }
}
