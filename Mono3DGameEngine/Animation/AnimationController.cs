using System;
using System.Collections.Generic;
using System.Linq;

namespace Mono3DGameEngine.Animation
{
    /// <summary>
    /// Controls animation playback and manages animation states
    /// </summary>
    public class AnimationController
    {
        private Dictionary<string, AnimationClip> clips;
        private Dictionary<string, AnimationState> states;
        private AnimationState currentState;
        private AnimationState nextState;
        private float transitionProgress;
        private float transitionDuration;
        private bool isTransitioning;
        private bool isStopped;
        private bool isPaused;

        public string CurrentStateName => currentState?.Name;
        public float CurrentTime => currentState?.CurrentTime ?? 0f;
        public bool IsPlaying => currentState != null && !currentState.IsPaused && !isPaused && !isStopped;
        public bool IsPaused => isPaused;
        public bool IsStopped => isStopped;
        public event Action<AnimationState> AnimationCompleted;

        public AnimationController()
        {
            clips = new Dictionary<string, AnimationClip>();
            states = new Dictionary<string, AnimationState>();
        }

        /// <summary>
        /// Add an animation clip
        /// </summary>
        public void AddClip(AnimationClip clip)
        {
            if (clip == null)
                throw new ArgumentNullException(nameof(clip));
            clips[clip.Name] = clip;
        }

        /// <summary>
        /// Create an animation state
        /// </summary>
        public AnimationState CreateState(string stateName, string clipName)
        {
            if (string.IsNullOrWhiteSpace(stateName))
                throw new ArgumentException("Animation state name cannot be empty.", nameof(stateName));
            if (!clips.TryGetValue(clipName, out AnimationClip clip))
                throw new ArgumentException($"Clip '{clipName}' not found");

            var state = new AnimationState(stateName, clip);
            state.OnAnimationComplete += () => AnimationCompleted?.Invoke(state);
            states[stateName] = state;
            return state;
        }

        /// <summary>
        /// Play an animation state
        /// </summary>
        public void Play(string stateName, float transitionTime = 0f)
        {
            if (!float.IsFinite(transitionTime) || transitionTime < 0f)
                throw new ArgumentOutOfRangeException(nameof(transitionTime), "Transition time must be finite and non-negative.");
            if (!states.TryGetValue(stateName, out AnimationState state))
                throw new ArgumentException($"State '{stateName}' not found");
            isStopped = false;
            isPaused = false;
            if (ReferenceEquals(currentState, state) && !isTransitioning)
            {
                if (currentState.IsPaused)
                    currentState.Reset();
                return;
            }

            if (currentState != null && transitionTime > 0f)
            {
                // Smooth transition
                nextState = state;
                nextState.Reset();
                transitionDuration = transitionTime;
                transitionProgress = 0f;
                isTransitioning = true;
            }
            else
            {
                // Immediate switch
                currentState = state;
                currentState.Reset();
                nextState = null;
                isTransitioning = false;
            }
        }

        /// <summary>
        /// Stop the current animation
        /// </summary>
        public void Stop()
        {
            isStopped = true;
            if (currentState != null)
            {
                currentState.Stop();
            }
            nextState?.Stop();
            nextState = null;
            isTransitioning = false;
        }

        /// <summary>
        /// Pause the current animation
        /// </summary>
        public void Pause()
        {
            isPaused = true;
            currentState?.Pause();
            nextState?.Pause();
        }

        /// <summary>
        /// Resume the current animation
        /// </summary>
        public void Resume()
        {
            isStopped = false;
            isPaused = false;
            currentState?.Resume();
            nextState?.Resume();
        }

        /// <summary>
        /// Update the animation controller
        /// </summary>
        public void Update(float deltaTime)
        {
            if (!float.IsFinite(deltaTime) || deltaTime < 0f)
                throw new ArgumentOutOfRangeException(nameof(deltaTime), "Elapsed time must be finite and non-negative.");
            if (isStopped || isPaused || currentState == null)
                return;

            if (isTransitioning)
            {
                // Update both states during transition
                currentState.Update(deltaTime);
                nextState.Update(deltaTime);

                transitionProgress += deltaTime;
                if (transitionProgress >= transitionDuration)
                {
                    // Transition complete
                    currentState = nextState;
                    nextState = null;
                    isTransitioning = false;
                }
            }
            else
            {
                currentState.Update(deltaTime);
            }
        }

        /// <summary>
        /// Sample the current animation state
        /// </summary>
        public Dictionary<string, BoneTransform> Sample(IReadOnlyDictionary<string, BoneTransform> defaultPose = null)
        {
            if (isStopped || currentState == null)
                return new Dictionary<string, BoneTransform>();

            if (isTransitioning)
            {
                // Blend between current and next state
                float weight = transitionProgress / transitionDuration;
                return BlendStates(currentState, nextState, weight, defaultPose);
            }

            return currentState.Sample(defaultPose);
        }

        /// <summary>
        /// Set animation speed multiplier
        /// </summary>
        public void SetSpeed(float speed)
        {
            if (!float.IsFinite(speed) || speed < 0f)
                throw new ArgumentOutOfRangeException(nameof(speed), "Animation speed must be finite and non-negative.");
            if (currentState != null)
                currentState.Speed = speed;
            if (nextState != null)
                nextState.Speed = speed;
        }

        /// <summary>
        /// Check if a state exists
        /// </summary>
        public bool HasState(string stateName)
        {
            return states.ContainsKey(stateName);
        }

        /// <summary>
        /// Get a state by name
        /// </summary>
        public AnimationState GetState(string stateName)
        {
            return states.TryGetValue(stateName, out var state) ? state : null;
        }

        private Dictionary<string, BoneTransform> BlendStates(
            AnimationState stateA,
            AnimationState stateB,
            float weight,
            IReadOnlyDictionary<string, BoneTransform> defaultPose)
        {
            var sampleA = stateA.Sample(defaultPose);
            var sampleB = stateB.Sample(defaultPose);
            var result = new Dictionary<string, BoneTransform>();

            // Combine bone names from both states
            var allBones = sampleA.Keys.Union(sampleB.Keys);

            foreach (var boneName in allBones)
            {
                BoneTransform fallback = defaultPose != null && defaultPose.TryGetValue(boneName, out BoneTransform pose)
                    ? pose
                    : BoneTransform.Identity;
                var transformA = sampleA.ContainsKey(boneName) ? sampleA[boneName] : fallback;
                var transformB = sampleB.ContainsKey(boneName) ? sampleB[boneName] : fallback;
                
                result[boneName] = BoneTransform.Blend(transformA, transformB, weight);
            }

            return result;
        }
    }

    /// <summary>
    /// Represents a playable animation state
    /// </summary>
    public class AnimationState
    {
        private bool _isCompleted;
        private float _speed = 1f;

        public string Name { get; private set; }
        public AnimationClip Clip { get; private set; }
        public float CurrentTime { get; private set; }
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
        public bool IsPaused { get; private set; }
        public bool IsCompleted => _isCompleted;
        public bool IsLooping => Clip.IsLooping;

        public event Action OnAnimationComplete;

        public AnimationState(string name, AnimationClip clip)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Animation state name cannot be empty.", nameof(name));
            Clip = clip ?? throw new ArgumentNullException(nameof(clip));
            Name = name;
            CurrentTime = 0f;
        }

        /// <summary>
        /// Update the animation state
        /// </summary>
        public void Update(float deltaTime)
        {
            if (IsPaused || _isCompleted)
                return;

            if (!float.IsFinite(deltaTime) || deltaTime < 0f)
                throw new ArgumentOutOfRangeException(nameof(deltaTime), "Elapsed time must be finite and non-negative.");
            if (Clip.Duration <= 0f)
            {
                if (!Clip.IsLooping)
                {
                    _isCompleted = true;
                    IsPaused = true;
                    OnAnimationComplete?.Invoke();
                }
                return;
            }

            CurrentTime += deltaTime * Speed;

            if (CurrentTime >= Clip.Duration)
            {
                if (Clip.IsLooping)
                {
                    CurrentTime = CurrentTime % Clip.Duration;
                }
                else
                {
                    CurrentTime = Clip.Duration;
                    _isCompleted = true;
                    IsPaused = true;
                    OnAnimationComplete?.Invoke();
                }
            }
        }

        /// <summary>
        /// Sample the animation at the current time
        /// </summary>
        public Dictionary<string, BoneTransform> Sample(IReadOnlyDictionary<string, BoneTransform> defaultPose = null)
        {
            return Clip.Sample(CurrentTime, defaultPose);
        }

        /// <summary>
        /// Reset the animation to the beginning
        /// </summary>
        public void Reset()
        {
            CurrentTime = 0f;
            IsPaused = false;
            _isCompleted = false;
        }

        /// <summary>
        /// Stop the animation
        /// </summary>
        public void Stop()
        {
            CurrentTime = 0f;
            IsPaused = true;
            _isCompleted = false;
        }

        /// <summary>
        /// Pause the animation
        /// </summary>
        public void Pause()
        {
            IsPaused = true;
        }

        /// <summary>
        /// Resume the animation
        /// </summary>
        public void Resume()
        {
            if (!_isCompleted)
                IsPaused = false;
        }

        /// <summary>
        /// Seek to a specific time in the animation
        /// </summary>
        public void SetTime(float time)
        {
            if (!float.IsFinite(time))
                throw new ArgumentOutOfRangeException(nameof(time), "Animation time must be finite.");
            CurrentTime = Math.Clamp(time, 0f, Clip.Duration);
            _isCompleted = false;
            IsPaused = false;
        }

        /// <summary>
        /// Get the normalized time (0-1) of the animation
        /// </summary>
        public float GetNormalizedTime()
        {
            return Clip.Duration > 0 ? CurrentTime / Clip.Duration : 0f;
        }
    }
}
