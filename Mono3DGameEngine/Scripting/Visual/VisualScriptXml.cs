using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using Microsoft.Xna.Framework;
using Mono3DGameEngine.Scene;

namespace Mono3DGameEngine.Scripting.Visual;

public sealed class VisualScriptXmlException : Exception
{
    public VisualScriptXmlException(string message) : base(message) { }
    public VisualScriptXmlException(string message, Exception inner) : base(message, inner) { }
}

public sealed class VisualScriptComponent : Component
{
    private VisualScriptExecutor _executor;
    private bool _isInitialized;

    public string SourcePath { get; private set; }
    public VisualScript Script { get; private set; }
    public VisualScriptExecutor Executor => _executor;

    public void LoadXml(string xml)
    {
        if (string.IsNullOrWhiteSpace(xml))
            throw new ArgumentException("Visual script XML cannot be empty.", nameof(xml));

        Script = VisualScriptXml.Load(xml);
        SourcePath = null;
        RebuildExecutor();
    }

    public void LoadXmlFile(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("Visual script path cannot be empty.", nameof(path));

        string fullPath = Path.GetFullPath(path);
        if (!File.Exists(fullPath))
            throw new FileNotFoundException("Visual script XML was not found.", fullPath);

        SourcePath = fullPath;
        Script = VisualScriptXml.Load(File.ReadAllText(fullPath));
        RebuildExecutor();
    }

    public override void Initialize()
    {
        _isInitialized = true;
        if (Script == null)
            return;
        RebuildExecutor();
        _executor.Start();
    }

    public override void Update(GameTime gameTime)
    {
        _executor?.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
    }

    public override void Destroy()
    {
        _isInitialized = false;
        _executor?.Stop();
        _executor = null;
    }

    public void Reload()
    {
        if (SourcePath != null)
        {
            LoadXmlFile(SourcePath);
            if (IsEnabled)
                _executor.Start();
        }
    }

    private void RebuildExecutor()
    {
        _executor?.Stop();
        _executor = new VisualScriptExecutor(Script, GameObject);
        if (_isInitialized)
            _executor.Start();
    }
}

public static class VisualScriptXml
{
    public static VisualScript LoadFile(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("Visual script path cannot be empty.", nameof(path));
        if (!File.Exists(path))
            throw new FileNotFoundException("Visual script XML was not found.", path);
        return Load(File.ReadAllText(path));
    }

    public static VisualScript Load(string xml)
    {
        try
        {
            XDocument document = XDocument.Parse(xml, LoadOptions.PreserveWhitespace);
            XElement root = document.Root ?? throw new VisualScriptXmlException("Visual script XML has no root element.");
            if (!string.Equals(root.Name.LocalName, "VisualScript", StringComparison.Ordinal))
                throw new VisualScriptXmlException("Root element must be <VisualScript>.");

            string name = root.Attribute("name")?.Value?.Trim();
            if (string.IsNullOrWhiteSpace(name))
                throw new VisualScriptXmlException("VisualScript name is required.");

            var script = new VisualScript(name);
            XElement variables = root.Element("Variables");
            if (variables != null)
            {
                foreach (XElement variable in variables.Elements("Variable"))
                {
                    string variableName = RequiredAttribute(variable, "name");
                    string typeName = variable.Attribute("type")?.Value ?? "string";
                    string value = variable.Attribute("value")?.Value ?? string.Empty;
                    script.SetDefaultVariable(variableName, ParseValue(typeName, value));
                }
            }

            var nodesById = new Dictionary<string, ScriptNode>(StringComparer.Ordinal);
            XElement nodesElement = root.Element("Nodes") ?? throw new VisualScriptXmlException("<Nodes> is required.");
            foreach (XElement nodeElement in nodesElement.Elements("Node"))
            {
                string id = RequiredAttribute(nodeElement, "id");
                if (nodesById.ContainsKey(id))
                    throw new VisualScriptXmlException($"Duplicate node id '{id}'.");

                ScriptNode node = CreateNode(nodeElement);
                if (nodeElement.Attribute("name") is XAttribute nodeName)
                    node.Name = nodeName.Value;
                if (float.TryParse(nodeElement.Attribute("x")?.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float x))
                    node.PositionX = x;
                if (float.TryParse(nodeElement.Attribute("y")?.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float y))
                    node.PositionY = y;

                XElement properties = nodeElement.Element("Properties");
                if (properties != null)
                    ApplyProperties(node, properties);

                script.AddNode(node);
                nodesById.Add(id, node);
            }

            XElement connections = root.Element("Connections");
            if (connections != null)
            {
                foreach (XElement connection in connections.Elements("Connection"))
                {
                    string sourceId = RequiredAttribute(connection, "source");
                    string sourcePin = RequiredAttribute(connection, "sourcePin");
                    string targetId = RequiredAttribute(connection, "target");
                    string targetPin = RequiredAttribute(connection, "targetPin");

                    if (!nodesById.TryGetValue(sourceId, out ScriptNode source))
                        throw new VisualScriptXmlException($"Connection source node '{sourceId}' was not found.");
                    if (!nodesById.TryGetValue(targetId, out ScriptNode target))
                        throw new VisualScriptXmlException($"Connection target node '{targetId}' was not found.");

                    script.Connect(source, sourcePin, target, targetPin);
                }
            }

            XElement inputs = root.Element("PinDefaults");
            if (inputs != null)
            {
                foreach (XElement input in inputs.Elements("Pin"))
                {
                    string nodeId = RequiredAttribute(input, "node");
                    string pinName = RequiredAttribute(input, "pin");
                    string typeName = input.Attribute("type")?.Value ?? "string";
                    if (!nodesById.TryGetValue(nodeId, out ScriptNode node))
                        throw new VisualScriptXmlException($"Pin default node '{nodeId}' was not found.");
                    if (!node.InputPins.TryGetValue(pinName, out NodePin pin))
                        throw new VisualScriptXmlException($"Input pin '{pinName}' was not found on node '{nodeId}'.");
                    pin.DefaultValue = ParseValue(typeName, input.Attribute("value")?.Value ?? string.Empty);
                }
            }

            return script;
        }
        catch (VisualScriptXmlException)
        {
            throw;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Xml.XmlException)
        {
            throw new VisualScriptXmlException("Visual script XML could not be loaded.", exception);
        }
    }

    public static string Save(VisualScript script)
    {
        ArgumentNullException.ThrowIfNull(script);

        var document = new XDocument(new XDeclaration("1.0", "utf-8", "yes"));
        var root = new XElement("VisualScript", new XAttribute("name", script.Name ?? "Untitled Script"));

        var variables = new XElement("Variables");
        foreach (KeyValuePair<string, object> variable in script.DefaultVariables)
        {
            variables.Add(new XElement("Variable",
                new XAttribute("name", variable.Key),
                new XAttribute("type", GetValueType(variable.Value)),
                new XAttribute("value", FormatValue(variable.Value))));
        }
        root.Add(variables);

        var idByNode = new Dictionary<ScriptNode, string>();
        var nodes = new XElement("Nodes");
        for (int index = 0; index < script.Nodes.Count; index++)
        {
            ScriptNode node = script.Nodes[index];
            string id = $"node_{index + 1}";
            idByNode.Add(node, id);
            XElement nodeElement = new XElement("Node",
                new XAttribute("id", id),
                new XAttribute("type", node.GetType().Name),
                new XAttribute("name", node.Name ?? node.GetType().Name),
                new XAttribute("x", node.PositionX.ToString(CultureInfo.InvariantCulture)),
                new XAttribute("y", node.PositionY.ToString(CultureInfo.InvariantCulture)));

            var properties = new XElement("Properties");
            if (node is GetVariableNode getVariable)
                properties.Add(new XElement("Property", new XAttribute("name", "VariableName"), new XAttribute("value", getVariable.VariableName)));
            if (node is SetVariableNode setVariable)
                properties.Add(new XElement("Property", new XAttribute("name", "VariableName"), new XAttribute("value", setVariable.VariableName)));
            if (properties.HasElements)
                nodeElement.Add(properties);

            nodes.Add(nodeElement);
        }
        root.Add(nodes);

        var connections = new XElement("Connections");
        foreach (ScriptNode source in script.Nodes)
        {
            foreach (KeyValuePair<string, NodePin> output in source.OutputPins)
            {
                NodePin target = output.Value.ConnectedTo;
                if (target == null)
                    continue;
                ScriptNode targetNode = script.Nodes.FirstOrDefault(candidate => candidate.InputPins.Values.Contains(target));
                if (targetNode == null)
                    continue;
                string targetPin = targetNode.InputPins.FirstOrDefault(pair => ReferenceEquals(pair.Value, target)).Key;
                if (targetPin == null)
                    continue;
                connections.Add(new XElement("Connection",
                    new XAttribute("source", idByNode[source]),
                    new XAttribute("sourcePin", output.Key),
                    new XAttribute("target", idByNode[targetNode]),
                    new XAttribute("targetPin", targetPin)));
            }
        }
        root.Add(connections);

        var pinDefaults = new XElement("PinDefaults");
        foreach (ScriptNode node in script.Nodes)
        {
            foreach (KeyValuePair<string, NodePin> input in node.InputPins)
            {
                if (input.Value.DefaultValue == null || input.Value.ConnectedTo != null)
                    continue;
                pinDefaults.Add(new XElement("Pin",
                    new XAttribute("node", idByNode[node]),
                    new XAttribute("pin", input.Key),
                    new XAttribute("type", GetValueType(input.Value.DefaultValue)),
                    new XAttribute("value", FormatValue(input.Value.DefaultValue))));
            }
        }
        root.Add(pinDefaults);

        document.Add(root);
        return document.ToString(SaveOptions.DisableFormatting);
    }

    private static ScriptNode CreateNode(XElement element)
    {
        string type = RequiredAttribute(element, "type");
        return type switch
        {
            "OnStartNode" => new OnStartNode(),
            "OnUpdateNode" => new OnUpdateNode(),
            "BranchNode" => new BranchNode(),
            "SequenceNode" => new SequenceNode(),
            "ForLoopNode" => new ForLoopNode(),
            "AddNode" => new AddNode(),
            "SubtractNode" => new SubtractNode(),
            "MultiplyNode" => new MultiplyNode(),
            "DivideNode" => new DivideNode(),
            "GreaterThanNode" => new GreaterThanNode(),
            "LessThanNode" => new LessThanNode(),
            "EqualsNode" => new EqualsNode(),
            "GetVariableNode" => new GetVariableNode(),
            "SetVariableNode" => new SetVariableNode(),
            "MakeVector3Node" => new MakeVector3Node(),
            "BreakVector3Node" => new BreakVector3Node(),
            "PrintNode" => new PrintNode(),
            _ => throw new VisualScriptXmlException($"Unknown visual script node type '{type}'.")
        };
    }

    private static void ApplyProperties(ScriptNode node, XElement properties)
    {
        foreach (XElement property in properties.Elements("Property"))
        {
            string name = RequiredAttribute(property, "name");
            string value = property.Attribute("value")?.Value ?? string.Empty;
            if (node is GetVariableNode getVariable && name == "VariableName")
                getVariable.VariableName = value;
            else if (node is SetVariableNode setVariable && name == "VariableName")
                setVariable.VariableName = value;
            else
                throw new VisualScriptXmlException($"Unknown property '{name}' on node '{node.GetType().Name}'.");
        }
    }

    private static string RequiredAttribute(XElement element, string name)
    {
        string value = element.Attribute(name)?.Value?.Trim();
        if (string.IsNullOrWhiteSpace(value))
            throw new VisualScriptXmlException($"Element <{element.Name.LocalName}> requires attribute '{name}'.");
        return value;
    }

    private static object ParseValue(string type, string value)
    {
        return type.ToLowerInvariant() switch
        {
            "bool" or "boolean" => bool.Parse(value),
            "int" or "integer" => int.Parse(value, CultureInfo.InvariantCulture),
            "float" or "single" => float.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture),
            "double" => double.Parse(value, CultureInfo.InvariantCulture),
            "vector3" => ParseVector3(value),
            "string" or _ => value
        };
    }

    private static Vector3 ParseVector3(string value)
    {
        string[] parts = value.Split(',');
        if (parts.Length != 3)
            throw new VisualScriptXmlException("Vector3 value must use x,y,z format.");
        return new Vector3(
            float.Parse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture),
            float.Parse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture),
            float.Parse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture));
    }

    private static string GetValueType(object value)
    {
        return value switch
        {
            bool => "bool",
            int => "int",
            float => "float",
            double => "double",
            Vector3 => "vector3",
            _ => "string"
        };
    }

    private static string FormatValue(object value)
    {
        return value switch
        {
            bool b => b ? "true" : "false",
            int i => i.ToString(CultureInfo.InvariantCulture),
            float f => f.ToString(CultureInfo.InvariantCulture),
            double d => d.ToString(CultureInfo.InvariantCulture),
            Vector3 v => string.Join(",", v.X.ToString(CultureInfo.InvariantCulture), v.Y.ToString(CultureInfo.InvariantCulture), v.Z.ToString(CultureInfo.InvariantCulture)),
            _ => value?.ToString() ?? string.Empty
        };
    }
}
