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

        public string CurrentStateName => currentState?.Name;
        public float CurrentTime => currentState?.CurrentTime ?? 0f;
        public bool IsPlaying => currentState != null && !currentState.IsPaused;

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
            clips[clip.Name] = clip;
        }

        /// <summary>
        /// Create an animation state
        /// </summary>
        public AnimationState CreateState(string stateName, string clipName)
        {
            if (!clips.ContainsKey(clipName))
                throw new ArgumentException($"Clip '{clipName}' not found");

            var state = new AnimationState(stateName, clips[clipName]);
            states[stateName] = state;
            return state;
        }

        /// <summary>
        /// Play an animation state
        /// </summary>
        public void Play(string stateName, float transitionTime = 0f)
        {
            if (!states.ContainsKey(stateName))
                throw new ArgumentException($"State '{stateName}' not found");

            if (currentState != null && transitionTime > 0f)
            {
                // Smooth transition
                nextState = states[stateName];
                nextState.Reset();
                transitionDuration = transitionTime;
                transitionProgress = 0f;
                isTransitioning = true;
            }
            else
            {
                // Immediate switch
                currentState = states[stateName];
                currentState.Reset();
                isTransitioning = false;
            }
        }

        /// <summary>
        /// Stop the current animation
        /// </summary>
        public void Stop()
        {
            if (currentState != null)
            {
                currentState.Stop();
            }
            isTransitioning = false;
        }

        /// <summary>
        /// Pause the current animation
        /// </summary>
        public void Pause()
        {
            currentState?.Pause();
        }

        /// <summary>
        /// Resume the current animation
        /// </summary>
        public void Resume()
        {
            currentState?.Resume();
        }

        /// <summary>
        /// Update the animation controller
        /// </summary>
        public void Update(float deltaTime)
        {
            if (currentState == null)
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
        public Dictionary<string, BoneTransform> Sample()
        {
            if (currentState == null)
                return new Dictionary<string, BoneTransform>();

            if (isTransitioning)
            {
                // Blend between current and next state
                float weight = transitionProgress / transitionDuration;
                return BlendStates(currentState, nextState, weight);
            }

            return currentState.Sample();
        }

        /// <summary>
        /// Set animation speed multiplier
        /// </summary>
        public void SetSpeed(float speed)
        {
            if (currentState != null)
                currentState.Speed = speed;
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

        private Dictionary<string, BoneTransform> BlendStates(AnimationState stateA, AnimationState stateB, float weight)
        {
            var sampleA = stateA.Sample();
            var sampleB = stateB.Sample();
            var result = new Dictionary<string, BoneTransform>();

            // Combine bone names from both states
            var allBones = sampleA.Keys.Union(sampleB.Keys);

            foreach (var boneName in allBones)
            {
                var transformA = sampleA.ContainsKey(boneName) ? sampleA[boneName] : BoneTransform.Identity;
                var transformB = sampleB.ContainsKey(boneName) ? sampleB[boneName] : BoneTransform.Identity;
                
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
        public string Name { get; private set; }
        public AnimationClip Clip { get; private set; }
        public float CurrentTime { get; private set; }
        public float Speed { get; set; } = 1f;
        public bool IsPaused { get; private set; }
        public bool IsLooping => Clip.IsLooping;

        public event Action OnAnimationComplete;

        public AnimationState(string name, AnimationClip clip)
        {
            Name = name;
            Clip = clip;
            CurrentTime = 0f;
        }

        /// <summary>
        /// Update the animation state
        /// </summary>
        public void Update(float deltaTime)
        {
            if (IsPaused)
                return;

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
                    OnAnimationComplete?.Invoke();
                }
            }
        }

        /// <summary>
        /// Sample the animation at the current time
        /// </summary>
        public Dictionary<string, BoneTransform> Sample()
        {
            return Clip.Sample(CurrentTime);
        }

        /// <summary>
        /// Reset the animation to the beginning
        /// </summary>
        public void Reset()
        {
            CurrentTime = 0f;
            IsPaused = false;
        }

        /// <summary>
        /// Stop the animation
        /// </summary>
        public void Stop()
        {
            CurrentTime = 0f;
            IsPaused = true;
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
            IsPaused = false;
        }

        /// <summary>
        /// Seek to a specific time in the animation
        /// </summary>
        public void SetTime(float time)
        {
            CurrentTime = Math.Clamp(time, 0f, Clip.Duration);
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
