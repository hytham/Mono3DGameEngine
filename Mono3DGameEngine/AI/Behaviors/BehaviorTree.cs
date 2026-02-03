using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Mono3DGameEngine.Scene;

namespace Mono3DGameEngine.AI.Behaviors
{
    /// <summary>
    /// AI behavior tree system for complex NPC behaviors
    /// </summary>
    public class BehaviorTree : Component
    {
        private BehaviorNode _rootNode;
        private float _updateInterval = 0.1f;
        private float _updateTimer = 0f;
        private Dictionary<string, object> _blackboard = new Dictionary<string, object>();

        public bool IsRunning { get; private set; }
        public NodeStatus CurrentStatus { get; private set; }

        public BehaviorTree()
        {
            // Root node can be set after construction
        }

        public void SetRoot(BehaviorNode root)
        {
            _rootNode = root;
        }

        public override void Update(GameTime gameTime)
        {
            if (!IsRunning || _rootNode == null)
                return;

            _updateTimer += (float)gameTime.ElapsedGameTime.TotalSeconds;
            
            if (_updateTimer >= _updateInterval)
            {
                _updateTimer = 0f;
                CurrentStatus = _rootNode.Tick(this);
            }
        }

        /// <summary>
        /// Start the behavior tree
        /// </summary>
        public void Start()
        {
            IsRunning = true;
        }

        /// <summary>
        /// Stop the behavior tree
        /// </summary>
        public void Stop()
        {
            IsRunning = false;
        }

        /// <summary>
        /// Get value from blackboard
        /// </summary>
        public T GetValue<T>(string key)
        {
            if (_blackboard.TryGetValue(key, out var value) && value is T typedValue)
                return typedValue;
            return default(T);
        }

        /// <summary>
        /// Set value in blackboard
        /// </summary>
        public void SetValue(string key, object value)
        {
            _blackboard[key] = value;
        }

        /// <summary>
        /// Check if blackboard has key
        /// </summary>
        public bool HasValue(string key)
        {
            return _blackboard.ContainsKey(key);
        }
    }

    /// <summary>
    /// Base class for behavior tree nodes
    /// </summary>
    public abstract class BehaviorNode
    {
        public abstract NodeStatus Tick(BehaviorTree tree);
    }

    /// <summary>
    /// Selector node - tries children until one succeeds
    /// </summary>
    public class SelectorNode : BehaviorNode
    {
        private List<BehaviorNode> _children;

        public SelectorNode(params BehaviorNode[] children)
        {
            _children = children.ToList();
        }

        public override NodeStatus Tick(BehaviorTree tree)
        {
            foreach (var child in _children)
            {
                var status = child.Tick(tree);
                if (status != NodeStatus.Failure)
                    return status;
            }
            return NodeStatus.Failure;
        }
    }

    /// <summary>
    /// Sequence node - runs children in order until one fails
    /// </summary>
    public class SequenceNode : BehaviorNode
    {
        private List<BehaviorNode> _children;

        public SequenceNode(params BehaviorNode[] children)
        {
            _children = children.ToList();
        }

        public override NodeStatus Tick(BehaviorTree tree)
        {
            foreach (var child in _children)
            {
                var status = child.Tick(tree);
                if (status != NodeStatus.Success)
                    return status;
            }
            return NodeStatus.Success;
        }
    }

    /// <summary>
    /// Condition node - checks a condition
    /// </summary>
    public class ConditionNode : BehaviorNode
    {
        private Func<BehaviorTree, bool> _condition;

        public ConditionNode(Func<BehaviorTree, bool> condition)
        {
            _condition = condition;
        }

        public override NodeStatus Tick(BehaviorTree tree)
        {
            return _condition(tree) ? NodeStatus.Success : NodeStatus.Failure;
        }
    }

    /// <summary>
    /// Action node - performs an action
    /// </summary>
    public class ActionNode : BehaviorNode
    {
        private Func<BehaviorTree, NodeStatus> _action;

        public ActionNode(Func<BehaviorTree, NodeStatus> action)
        {
            _action = action;
        }

        public override NodeStatus Tick(BehaviorTree tree)
        {
            return _action(tree);
        }
    }

    /// <summary>
    /// AI-powered decision node using LLM
    /// </summary>
    public class AIDecisionNode : BehaviorNode
    {
        private string _decisionContext;
        private IAIProvider _provider;
        private NodeStatus _lastStatus = NodeStatus.Running;
        private bool _isPending = false;

        public AIDecisionNode(string context, IAIProvider provider = null)
        {
            _decisionContext = context;
            _provider = provider ?? AIProviderFactory.GetDefaultProvider();
        }

        public override NodeStatus Tick(BehaviorTree tree)
        {
            if (_isPending)
                return NodeStatus.Running;

            if (_provider == null)
                return NodeStatus.Failure;

            _isPending = true;
            _ = MakeDecisionAsync(tree);
            
            return NodeStatus.Running;
        }

        private async Task MakeDecisionAsync(BehaviorTree tree)
        {
            try
            {
                var prompt = $"As an AI agent, decide what to do: {_decisionContext}. ";
                prompt += "Respond with 'success', 'failure', or 'continue'.";

                var options = new AIRequestOptions
                {
                    Temperature = 0.5f,
                    MaxTokens = 50
                };

                var response = await _provider.GenerateTextAsync(prompt, options);
                response = response.ToLower();

                if (response.Contains("success"))
                    _lastStatus = NodeStatus.Success;
                else if (response.Contains("failure"))
                    _lastStatus = NodeStatus.Failure;
                else
                    _lastStatus = NodeStatus.Running;
            }
            catch
            {
                _lastStatus = NodeStatus.Failure;
            }
            finally
            {
                _isPending = false;
            }
        }
    }

    /// <summary>
    /// Status of behavior node execution
    /// </summary>
    public enum NodeStatus
    {
        Success,
        Failure,
        Running
    }
}
