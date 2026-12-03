using System;
using System.Collections.Generic;
using System.Linq;

namespace Mono3DGameEngine.Animation
{
    /// <summary>
    /// Advanced animation state machine with transitions and conditions
    /// </summary>
    public class AnimationStateMachine
    {
        private Dictionary<string, StateNode> states;
        private List<Transition> transitions;
        private StateNode currentState;
        private StateNode defaultState;
        private Dictionary<string, object> parameters;

        public string CurrentStateName => currentState?.Name;
        public AnimationController Controller { get; private set; }
        public event Action<string> StateChanged;

        public AnimationStateMachine(AnimationController controller)
        {
            Controller = controller ?? throw new ArgumentNullException(nameof(controller));
            states = new Dictionary<string, StateNode>();
            transitions = new List<Transition>();
            parameters = new Dictionary<string, object>();
        }

        /// <summary>
        /// Add a state to the state machine
        /// </summary>
        public StateNode AddState(string name, string animationStateName)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("State name cannot be empty.", nameof(name));
            if (!Controller.HasState(animationStateName))
                throw new ArgumentException($"Animation state '{animationStateName}' not found", nameof(animationStateName));
            if (states.ContainsKey(name))
                throw new ArgumentException($"A state named '{name}' already exists.", nameof(name));

            var node = new StateNode(name, animationStateName);
            states[name] = node;
            
            if (defaultState == null)
                defaultState = node;
                
            return node;
        }

        /// <summary>
        /// Set the default state
        /// </summary>
        public void SetDefaultState(string stateName)
        {
            if (!states.TryGetValue(stateName, out var state))
                throw new ArgumentException($"State '{stateName}' not found", nameof(stateName));
            defaultState = state;
        }

        /// <summary>
        /// Add a transition between states
        /// </summary>
        public Transition AddTransition(string fromState, string toState, float transitionTime = 0.2f)
        {
            if (!float.IsFinite(transitionTime) || transitionTime < 0f)
                throw new ArgumentOutOfRangeException(nameof(transitionTime), "Transition time must be finite and non-negative.");
            if (!states.ContainsKey(fromState))
                throw new ArgumentException($"State '{fromState}' not found");
            if (!states.ContainsKey(toState))
                throw new ArgumentException($"State '{toState}' not found");

            var transition = new Transition
            {
                FromState = fromState,
                ToState = toState,
                TransitionTime = transitionTime
            };

            transitions.Add(transition);
            return transition;
        }

        /// <summary>
        /// Set a parameter value
        /// </summary>
        public void SetParameter(string name, object value)
        {
            parameters[name] = value;
        }

        /// <summary>
        /// Get a parameter value
        /// </summary>
        public T GetParameter<T>(string name, T defaultValue = default)
        {
            if (parameters.TryGetValue(name, out var value) && value is T typedValue)
                return typedValue;
            return defaultValue;
        }

        /// <summary>
        /// Set a bool parameter
        /// </summary>
        public void SetBool(string name, bool value) => SetParameter(name, value);

        /// <summary>
        /// Set a float parameter
        /// </summary>
        public void SetFloat(string name, float value) => SetParameter(name, value);

        /// <summary>
        /// Set an int parameter
        /// </summary>
        public void SetInt(string name, int value) => SetParameter(name, value);

        /// <summary>
        /// Trigger a state transition
        /// </summary>
        public void SetTrigger(string name) => SetParameter(name, true);

        /// <summary>
        /// Start the state machine
        /// </summary>
        public void Start()
        {
            if (defaultState != null)
            {
                currentState = defaultState;
                Controller.GetState(currentState.AnimationStateName).Speed = currentState.Speed;
                Controller.Play(currentState.AnimationStateName);
                StateChanged?.Invoke(currentState.Name);
            }
        }

        /// <summary>
        /// Update the state machine
        /// </summary>
        public void Update(float deltaTime)
        {
            if (currentState == null || Controller.IsPaused || Controller.IsStopped)
                return;

            // Check for valid transitions
            var validTransition = transitions
                .Where(t => t.FromState == currentState.Name)
                .FirstOrDefault(t => t.Evaluate(this));

            if (validTransition != null)
            {
                // Perform transition
                var nextState = states[validTransition.ToState];
                currentState = nextState;
                Controller.GetState(currentState.AnimationStateName).Speed = currentState.Speed;
                Controller.Play(currentState.AnimationStateName, validTransition.TransitionTime);
                StateChanged?.Invoke(currentState.Name);

                // Reset trigger if used
                foreach (var condition in validTransition.Conditions)
                {
                    if (condition.Type == ConditionType.Trigger)
                    {
                        SetParameter(condition.ParameterName, false);
                    }
                }
            }

            Controller.Update(deltaTime);
        }

        /// <summary>
        /// Force transition to a specific state
        /// </summary>
        public void ForceState(string stateName, float transitionTime = 0.2f)
        {
            if (!states.TryGetValue(stateName, out var state))
                throw new ArgumentException($"State '{stateName}' not found", nameof(stateName));
            if (!float.IsFinite(transitionTime) || transitionTime < 0f)
                throw new ArgumentOutOfRangeException(nameof(transitionTime), "Transition time must be finite and non-negative.");

            currentState = state;
            Controller.GetState(currentState.AnimationStateName).Speed = currentState.Speed;
            Controller.Play(currentState.AnimationStateName, transitionTime);
            StateChanged?.Invoke(currentState.Name);
        }
    }

    /// <summary>
    /// A node in the animation state machine
    /// </summary>
    public class StateNode
    {
        private float _speed = 1f;

        public string Name { get; set; }
        public string AnimationStateName { get; set; }
        public float Speed
        {
            get => _speed;
            set
            {
                if (!float.IsFinite(value) || value < 0f)
                    throw new ArgumentOutOfRangeException(nameof(value), "Animation speed must be finite and non-negative.");
                _speed = value;
            }
        }

        public StateNode(string name, string animationStateName)
        {
            Name = name;
            AnimationStateName = animationStateName;
        }
    }

    /// <summary>
    /// A transition between two states
    /// </summary>
    public class Transition
    {
        public string FromState { get; set; }
        public string ToState { get; set; }
        public float TransitionTime { get; set; }
        public List<TransitionCondition> Conditions { get; private set; }

        public Transition()
        {
            Conditions = new List<TransitionCondition>();
        }

        /// <summary>
        /// Add a condition to the transition
        /// </summary>
        public Transition When(string parameterName, object expectedValue)
        {
            Conditions.Add(new TransitionCondition
            {
                ParameterName = parameterName,
                ExpectedValue = expectedValue,
                Type = ConditionType.Equals
            });
            return this;
        }

        /// <summary>
        /// Add a trigger condition
        /// </summary>
        public Transition OnTrigger(string triggerName)
        {
            Conditions.Add(new TransitionCondition
            {
                ParameterName = triggerName,
                Type = ConditionType.Trigger
            });
            return this;
        }

        /// <summary>
        /// Add a greater-than condition
        /// </summary>
        public Transition GreaterThan(string parameterName, float value)
        {
            Conditions.Add(new TransitionCondition
            {
                ParameterName = parameterName,
                ExpectedValue = value,
                Type = ConditionType.GreaterThan
            });
            return this;
        }

        /// <summary>
        /// Add a less-than condition
        /// </summary>
        public Transition LessThan(string parameterName, float value)
        {
            Conditions.Add(new TransitionCondition
            {
                ParameterName = parameterName,
                ExpectedValue = value,
                Type = ConditionType.LessThan
            });
            return this;
        }

        /// <summary>
        /// Evaluate all conditions
        /// </summary>
        public bool Evaluate(AnimationStateMachine stateMachine)
        {
            if (Conditions.Count == 0)
                return false;

            foreach (var condition in Conditions)
            {
                if (!condition.Evaluate(stateMachine))
                    return false;
            }

            return true;
        }
    }

    /// <summary>
    /// A condition for a state transition
    /// </summary>
    public class TransitionCondition
    {
        public string ParameterName { get; set; }
        public object ExpectedValue { get; set; }
        public ConditionType Type { get; set; }

        public bool Evaluate(AnimationStateMachine stateMachine)
        {
            var currentValue = stateMachine.GetParameter<object>(ParameterName);

            switch (Type)
            {
                case ConditionType.Equals:
                    return currentValue?.Equals(ExpectedValue) ?? false;

                case ConditionType.Trigger:
                    return stateMachine.GetParameter<bool>(ParameterName, false);

                case ConditionType.GreaterThan:
                    if (currentValue is float floatValue && ExpectedValue is float expectedFloat)
                        return floatValue > expectedFloat;
                    if (currentValue is int intValue && ExpectedValue is int expectedInt)
                        return intValue > expectedInt;
                    return false;

                case ConditionType.LessThan:
                    if (currentValue is float floatValue2 && ExpectedValue is float expectedFloat2)
                        return floatValue2 < expectedFloat2;
                    if (currentValue is int intValue2 && ExpectedValue is int expectedInt2)
                        return intValue2 < expectedInt2;
                    return false;

                default:
                    return false;
            }
        }
    }

    /// <summary>
    /// Types of transition conditions
    /// </summary>
    public enum ConditionType
    {
        Equals,
        GreaterThan,
        LessThan,
        Trigger
    }
}
