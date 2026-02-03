using Microsoft.Xna.Framework;
using Mono3DGameEngine.Core;
using System;
using System.Collections.Generic;

namespace Mono3DGameEngine.Animation
{
    /// <summary>
    /// Component that handles skeletal animation on a GameObject
    /// </summary>
    public class Animator : Component
    {
        public Skeleton Skeleton { get; private set; }
        public AnimationController Controller { get; private set; }
        public AnimationStateMachine StateMachine { get; private set; }
        public AnimationBlender Blender { get; private set; }

        public bool UseStateMachine { get; set; } = false;
        public bool UseBlender { get; set; } = false;
        public float Speed { get; set; } = 1f;

        private Dictionary<string, BoneTransform> currentPose;
        private Matrix[] boneMatrices;

        public event Action<string> OnAnimationStarted;
        public event Action<string> OnAnimationComplete;

        public Animator()
        {
            Controller = new AnimationController();
            Blender = new AnimationBlender();
            currentPose = new Dictionary<string, BoneTransform>();
        }

        /// <summary>
        /// Initialize the animator with a skeleton
        /// </summary>
        public void SetSkeleton(Skeleton skeleton)
        {
            Skeleton = skeleton?.Clone();
            if (Skeleton != null)
            {
                boneMatrices = new Matrix[Skeleton.BoneCount];
            }
        }

        /// <summary>
        /// Create and initialize a state machine
        /// </summary>
        public AnimationStateMachine CreateStateMachine()
        {
            StateMachine = new AnimationStateMachine(Controller);
            UseStateMachine = true;
            return StateMachine;
        }

        /// <summary>
        /// Play an animation
        /// </summary>
        public void Play(string animationName, float transitionTime = 0.2f)
        {
            if (UseStateMachine)
            {
                StateMachine?.ForceState(animationName, transitionTime);
            }
            else
            {
                Controller.Play(animationName, transitionTime);
                OnAnimationStarted?.Invoke(animationName);
            }
        }

        /// <summary>
        /// Stop the current animation
        /// </summary>
        public void Stop()
        {
            Controller.Stop();
        }

        /// <summary>
        /// Pause the current animation
        /// </summary>
        public void Pause()
        {
            Controller.Pause();
        }

        /// <summary>
        /// Resume the current animation
        /// </summary>
        public void Resume()
        {
            Controller.Resume();
        }

        /// <summary>
        /// Set an animation parameter (for state machine)
        /// </summary>
        public void SetParameter(string name, object value)
        {
            StateMachine?.SetParameter(name, value);
        }

        /// <summary>
        /// Set a bool parameter
        /// </summary>
        public void SetBool(string name, bool value)
        {
            StateMachine?.SetBool(name, value);
        }

        /// <summary>
        /// Set a float parameter
        /// </summary>
        public void SetFloat(string name, float value)
        {
            StateMachine?.SetFloat(name, value);
        }

        /// <summary>
        /// Set an int parameter
        /// </summary>
        public void SetInt(string name, int value)
        {
            StateMachine?.SetInt(name, value);
        }

        /// <summary>
        /// Trigger a state transition
        /// </summary>
        public void SetTrigger(string name)
        {
            StateMachine?.SetTrigger(name);
        }

        /// <summary>
        /// Get the current animation name
        /// </summary>
        public string GetCurrentAnimation()
        {
            if (UseStateMachine)
                return StateMachine?.CurrentStateName;
            return Controller.CurrentStateName;
        }

        /// <summary>
        /// Get the current animation time
        /// </summary>
        public float GetCurrentTime()
        {
            return Controller.CurrentTime;
        }

        /// <summary>
        /// Get the bone matrices for rendering
        /// </summary>
        public Matrix[] GetBoneMatrices()
        {
            return boneMatrices ?? Skeleton?.GetFinalTransforms();
        }

        /// <summary>
        /// Get a bone's world transform
        /// </summary>
        public Matrix GetBoneWorldTransform(string boneName)
        {
            return Skeleton?.GetBoneWorldTransform(boneName) ?? Matrix.Identity;
        }

        /// <summary>
        /// Attach an object to a bone
        /// </summary>
        public void AttachToBone(string boneName, GameObject obj)
        {
            if (Skeleton == null)
                return;

            // Store the bone attachment info
            var bone = Skeleton.GetBone(boneName);
            if (bone != null)
            {
                obj.Transform.Parent = GameObject.Transform;
                // The object will be updated in LateUpdate to follow the bone
            }
        }

        public override void Start()
        {
            base.Start();
            
            if (UseStateMachine && StateMachine != null)
            {
                StateMachine.Start();
            }

            // Subscribe to animation complete events
            if (Controller != null)
            {
                var states = typeof(AnimationController)
                    .GetField("states", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    ?.GetValue(Controller) as Dictionary<string, AnimationState>;

                if (states != null)
                {
                    foreach (var state in states.Values)
                    {
                        state.OnAnimationComplete += () => OnAnimationComplete?.Invoke(state.Name);
                    }
                }
            }
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            if (Skeleton == null)
                return;

            float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds * Speed;

            if (UseStateMachine && StateMachine != null)
            {
                StateMachine.Update(deltaTime);
            }
            else
            {
                Controller.Update(deltaTime);
            }

            // Sample the current animation
            if (UseBlender)
            {
                currentPose = Blender.BlendLayers();
            }
            else
            {
                currentPose = Controller.Sample();
            }

            // Apply the pose to the skeleton
            if (currentPose.Count > 0)
            {
                Skeleton.UpdateWithAnimation(currentPose);
                boneMatrices = Skeleton.GetFinalTransforms();
            }
        }

        public override void LateUpdate(GameTime gameTime)
        {
            base.LateUpdate(gameTime);

            // Update any objects attached to bones
            // This would need to be implemented with a bone attachment system
        }

        /// <summary>
        /// Crossfade to another animation
        /// </summary>
        public void Crossfade(string animationName, float duration = 0.3f)
        {
            Play(animationName, duration);
        }

        /// <summary>
        /// Check if currently playing a specific animation
        /// </summary>
        public bool IsPlaying(string animationName)
        {
            return GetCurrentAnimation() == animationName;
        }

        /// <summary>
        /// Set animation speed multiplier
        /// </summary>
        public void SetSpeed(float speed)
        {
            Speed = Math.Max(0f, speed);
        }
    }

    /// <summary>
    /// Simple sprite animator for 2D frame-based animations
    /// </summary>
    public class SpriteAnimator : Component
    {
        private Dictionary<string, SpriteAnimation> animations;
        private SpriteAnimation currentAnimation;
        private int currentFrame;
        private float frameTimer;
        private bool isPlaying;
        private bool isLooping = true;

        public string CurrentAnimationName { get; private set; }
        public int CurrentFrame => currentFrame;
        public bool IsPlaying => isPlaying;

        public event Action<string> OnAnimationComplete;

        public SpriteAnimator()
        {
            animations = new Dictionary<string, SpriteAnimation>();
        }

        /// <summary>
        /// Add a sprite animation
        /// </summary>
        public void AddAnimation(string name, SpriteAnimation animation)
        {
            animations[name] = animation;
        }

        /// <summary>
        /// Play a sprite animation
        /// </summary>
        public void Play(string animationName, bool loop = true)
        {
            if (animations.TryGetValue(animationName, out var animation))
            {
                currentAnimation = animation;
                CurrentAnimationName = animationName;
                currentFrame = 0;
                frameTimer = 0f;
                isPlaying = true;
                isLooping = loop;
            }
        }

        /// <summary>
        /// Stop the current animation
        /// </summary>
        public void Stop()
        {
            isPlaying = false;
            currentFrame = 0;
            frameTimer = 0f;
        }

        /// <summary>
        /// Pause the animation
        /// </summary>
        public void Pause()
        {
            isPlaying = false;
        }

        /// <summary>
        /// Resume the animation
        /// </summary>
        public void Resume()
        {
            isPlaying = true;
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            if (!isPlaying || currentAnimation == null)
                return;

            frameTimer += (float)gameTime.ElapsedGameTime.TotalSeconds;

            if (frameTimer >= currentAnimation.FrameDuration)
            {
                frameTimer = 0f;
                currentFrame++;

                if (currentFrame >= currentAnimation.FrameCount)
                {
                    if (isLooping)
                    {
                        currentFrame = 0;
                    }
                    else
                    {
                        currentFrame = currentAnimation.FrameCount - 1;
                        isPlaying = false;
                        OnAnimationComplete?.Invoke(CurrentAnimationName);
                    }
                }
            }
        }

        /// <summary>
        /// Get the current frame rectangle
        /// </summary>
        public Rectangle GetCurrentFrame()
        {
            return currentAnimation?.GetFrame(currentFrame) ?? Rectangle.Empty;
        }
    }

    /// <summary>
    /// Sprite animation data
    /// </summary>
    public class SpriteAnimation
    {
        public List<Rectangle> Frames { get; private set; }
        public float FrameDuration { get; set; }
        public int FrameCount => Frames.Count;

        public SpriteAnimation(float frameDuration = 0.1f)
        {
            Frames = new List<Rectangle>();
            FrameDuration = frameDuration;
        }

        public void AddFrame(Rectangle frame)
        {
            Frames.Add(frame);
        }

        public Rectangle GetFrame(int index)
        {
            if (index >= 0 && index < Frames.Count)
                return Frames[index];
            return Rectangle.Empty;
        }
    }
}
