using Microsoft.Xna.Framework;
using System;

namespace Mono3DGameEngine.Scripting.Visual
{
    // ============ Event Nodes ============

    /// <summary>
    /// Called when the script starts.
    /// </summary>
    public class OnStartNode : ScriptNode
    {
        public OnStartNode() : base("On Start")
        {
            AddExecutionOutput("Out");
        }

        public override NodePin Execute(ScriptExecutionContext context, NodePin entryPin = null)
        {
            return OutputPins["Out"];
        }
    }

    /// <summary>
    /// Called every frame.
    /// </summary>
    public class OnUpdateNode : ScriptNode
    {
        public OnUpdateNode() : base("On Update")
        {
            AddExecutionOutput("Out");
            AddOutput<float>("Delta Time");
        }

        public override NodePin Execute(ScriptExecutionContext context, NodePin entryPin = null)
        {
            return OutputPins["Out"];
        }

        protected override T GetOutputValue<T>(string pinName, ScriptExecutionContext context)
        {
            if (pinName == "Delta Time")
                return (T)(object)context.GetVariable<float>("DeltaTime");
            return base.GetOutputValue<T>(pinName, context);
        }
    }

    // ============ Flow Control Nodes ============

    /// <summary>
    /// Branches execution based on a condition.
    /// </summary>
    public class BranchNode : ScriptNode
    {
        public BranchNode() : base("Branch")
        {
            AddExecutionInput("In");
            AddInput<bool>("Condition", false);
            AddExecutionOutput("True");
            AddExecutionOutput("False");
        }

        public override NodePin Execute(ScriptExecutionContext context, NodePin entryPin = null)
        {
            bool condition = GetInputValue<bool>("Condition", context);
            return condition ? OutputPins["True"] : OutputPins["False"];
        }
    }

    /// <summary>
    /// Executes nodes in sequence.
    /// </summary>
    public class SequenceNode : ScriptNode
    {
        private int outputCount;

        public SequenceNode(int outputs = 2) : base("Sequence")
        {
            outputCount = outputs;
            AddExecutionInput("In");
            for (int i = 0; i < outputs; i++)
            {
                AddExecutionOutput($"Then {i}");
            }
        }

        public override NodePin Execute(ScriptExecutionContext context, NodePin entryPin = null)
        {
            // Returns first output, executor will handle sequence
            return OutputPins["Then 0"];
        }
    }

    /// <summary>
    /// Loops a specific number of times.
    /// </summary>
    public class ForLoopNode : ScriptNode
    {
        public ForLoopNode() : base("For Loop")
        {
            AddExecutionInput("In");
            AddInput<int>("First Index", 0);
            AddInput<int>("Last Index", 10);
            AddExecutionOutput("Loop Body");
            AddExecutionOutput("Completed");
            AddOutput<int>("Index");
        }

        public override NodePin Execute(ScriptExecutionContext context, NodePin entryPin = null)
        {
            int first = GetInputValue<int>("First Index", context);
            int last = GetInputValue<int>("Last Index", context);
            
            for (int i = first; i <= last; i++)
            {
                SetOutputValue("Index", i, context);
                context.SetVariable($"Loop_{Id}_Index", i);
                // Executor should handle loop body
            }

            return OutputPins["Completed"];
        }

        protected override T GetOutputValue<T>(string pinName, ScriptExecutionContext context)
        {
            if (pinName == "Index")
                return (T)(object)context.GetVariable<int>($"Loop_{Id}_Index");
            return base.GetOutputValue<T>(pinName, context);
        }
    }

    // ============ Math Nodes ============

    public class AddNode : ScriptNode
    {
        public AddNode() : base("Add")
        {
            AddInput<float>("A", 0f);
            AddInput<float>("B", 0f);
            AddOutput<float>("Result");
        }

        public override NodePin Execute(ScriptExecutionContext context, NodePin entryPin = null)
        {
            return null; // Pure node, no execution
        }

        protected override T GetOutputValue<T>(string pinName, ScriptExecutionContext context)
        {
            if (pinName == "Result")
            {
                float a = GetInputValue<float>("A", context);
                float b = GetInputValue<float>("B", context);
                return (T)(object)(a + b);
            }
            return base.GetOutputValue<T>(pinName, context);
        }
    }

    public class SubtractNode : ScriptNode
    {
        public SubtractNode() : base("Subtract")
        {
            AddInput<float>("A", 0f);
            AddInput<float>("B", 0f);
            AddOutput<float>("Result");
        }

        public override NodePin Execute(ScriptExecutionContext context, NodePin entryPin = null)
        {
            return null;
        }

        protected override T GetOutputValue<T>(string pinName, ScriptExecutionContext context)
        {
            if (pinName == "Result")
                return (T)(object)(GetInputValue<float>("A", context) - GetInputValue<float>("B", context));
            return base.GetOutputValue<T>(pinName, context);
        }
    }

    public class MultiplyNode : ScriptNode
    {
        public MultiplyNode() : base("Multiply")
        {
            AddInput<float>("A", 1f);
            AddInput<float>("B", 1f);
            AddOutput<float>("Result");
        }

        public override NodePin Execute(ScriptExecutionContext context, NodePin entryPin = null)
        {
            return null;
        }

        protected override T GetOutputValue<T>(string pinName, ScriptExecutionContext context)
        {
            if (pinName == "Result")
                return (T)(object)(GetInputValue<float>("A", context) * GetInputValue<float>("B", context));
            return base.GetOutputValue<T>(pinName, context);
        }
    }

    public class DivideNode : ScriptNode
    {
        public DivideNode() : base("Divide")
        {
            AddInput<float>("A", 1f);
            AddInput<float>("B", 1f);
            AddOutput<float>("Result");
        }

        public override NodePin Execute(ScriptExecutionContext context, NodePin entryPin = null)
        {
            return null;
        }

        protected override T GetOutputValue<T>(string pinName, ScriptExecutionContext context)
        {
            if (pinName == "Result")
            {
                float b = GetInputValue<float>("B", context);
                if (Math.Abs(b) < 0.0001f) return default;
                return (T)(object)(GetInputValue<float>("A", context) / b);
            }
            return base.GetOutputValue<T>(pinName, context);
        }
    }

    // ============ Comparison Nodes ============

    public class GreaterThanNode : ScriptNode
    {
        public GreaterThanNode() : base("Greater Than")
        {
            AddInput<float>("A", 0f);
            AddInput<float>("B", 0f);
            AddOutput<bool>("Result");
        }

        public override NodePin Execute(ScriptExecutionContext context, NodePin entryPin = null)
        {
            return null;
        }

        protected override T GetOutputValue<T>(string pinName, ScriptExecutionContext context)
        {
            if (pinName == "Result")
                return (T)(object)(GetInputValue<float>("A", context) > GetInputValue<float>("B", context));
            return base.GetOutputValue<T>(pinName, context);
        }
    }

    public class LessThanNode : ScriptNode
    {
        public LessThanNode() : base("Less Than")
        {
            AddInput<float>("A", 0f);
            AddInput<float>("B", 0f);
            AddOutput<bool>("Result");
        }

        public override NodePin Execute(ScriptExecutionContext context, NodePin entryPin = null)
        {
            return null;
        }

        protected override T GetOutputValue<T>(string pinName, ScriptExecutionContext context)
        {
            if (pinName == "Result")
                return (T)(object)(GetInputValue<float>("A", context) > GetInputValue<float>("B", context));
            return base.GetOutputValue<T>(pinName, context);
        }
    }

    public class EqualsNode : ScriptNode
    {
        public EqualsNode() : base("Equals")
        {
            AddInput<float>("A", 0f);
            AddInput<float>("B", 0f);
            AddOutput<bool>("Result");
        }

        public override NodePin Execute(ScriptExecutionContext context, NodePin entryPin = null)
        {
            return null;
        }

        protected override T GetOutputValue<T>(string pinName, ScriptExecutionContext context)
        {
            if (pinName == "Result")
                return (T)(object)(Math.Abs(GetInputValue<float>("A", context) - GetInputValue<float>("B", context)) < 0.0001f);
            return base.GetOutputValue<T>(pinName, context);
        }
    }

    // ============ Variable Nodes ============

    public class GetVariableNode : ScriptNode
    {
        public string VariableName { get; set; }

        public GetVariableNode(string variableName = "Variable") : base($"Get {variableName}")
        {
            VariableName = variableName;
            AddOutput<object>("Value");
        }

        public override NodePin Execute(ScriptExecutionContext context, NodePin entryPin = null)
        {
            return null;
        }

        protected override T GetOutputValue<T>(string pinName, ScriptExecutionContext context)
        {
            if (pinName == "Value")
                return context.GetVariable<T>(VariableName);
            return base.GetOutputValue<T>(pinName, context);
        }
    }

    public class SetVariableNode : ScriptNode
    {
        public string VariableName { get; set; }

        public SetVariableNode() : this("Variable") { }

        public SetVariableNode(string variableName) : base($"Set {variableName}")
        {
            VariableName = variableName;
            AddExecutionInput("In");
            AddInput<object>("Value");
            AddExecutionOutput("Out");
        }

        public override NodePin Execute(ScriptExecutionContext context, NodePin entryPin = null)
        {
            var value = GetInputValue<object>("Value", context);
            context.SetVariable(VariableName, value);
            return OutputPins["Out"];
        }
    }

    // ============ Vector3 Nodes ============

    public class MakeVector3Node : ScriptNode
    {
        public MakeVector3Node() : base("Make Vector3")
        {
            AddInput<float>("X", 0f);
            AddInput<float>("Y", 0f);
            AddInput<float>("Z", 0f);
            AddOutput<Vector3>("Vector");
        }

        public override NodePin Execute(ScriptExecutionContext context, NodePin entryPin = null)
        {
            return null;
        }

        protected override T GetOutputValue<T>(string pinName, ScriptExecutionContext context)
        {
            if (pinName == "Vector")
            {
                return (T)(object)new Vector3(
                    GetInputValue<float>("X", context),
                    GetInputValue<float>("Y", context),
                    GetInputValue<float>("Z", context)
                );
            }
            return base.GetOutputValue<T>(pinName, context);
        }
    }

    public class BreakVector3Node : ScriptNode
    {
        public BreakVector3Node() : base("Break Vector3")
        {
            AddInput<Vector3>("Vector");
            AddOutput<float>("X");
            AddOutput<float>("Y");
            AddOutput<float>("Z");
        }

        public override NodePin Execute(ScriptExecutionContext context, NodePin entryPin = null)
        {
            return null;
        }

        protected override T GetOutputValue<T>(string pinName, ScriptExecutionContext context)
        {
            var vec = GetInputValue<Vector3>("Vector", context);
            switch (pinName)
            {
                case "X": return (T)(object)vec.X;
                case "Y": return (T)(object)vec.Y;
                case "Z": return (T)(object)vec.Z;
            }
            return base.GetOutputValue<T>(pinName, context);
        }
    }

    // ============ Debug Nodes ============

    public class PrintNode : ScriptNode
    {
        public PrintNode() : base("Print")
        {
            AddExecutionInput("In");
            AddInput<string>("Message", "Hello World");
            AddExecutionOutput("Out");
        }

        public override NodePin Execute(ScriptExecutionContext context, NodePin entryPin = null)
        {
            string message = GetInputValue<string>("Message", context);
            Console.WriteLine($"[Script] {message}");
            return OutputPins["Out"];
        }
    }
}
