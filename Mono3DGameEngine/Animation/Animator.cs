using Microsoft.Xna.Framework;
using Mono3DGameEngine.Core;
using Mono3DGameEngine.Scene;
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
        private Dictionary<string, BoneTransform> currentPose;
        private Matrix[] boneMatrices;
        private readonly List<(string BoneName, GameObject Object)> boneAttachments = new List<(string, GameObject)>();
        private float _speed = 1f;
        private bool _hasStarted;

        public event Action<string> OnAnimationStarted;
        public event Action<string> OnAnimationComplete;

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

        public Animator()
        {
            Controller = new AnimationController();
            Blender = new AnimationBlender();
            currentPose = new Dictionary<string, BoneTransform>();
            Controller.AnimationCompleted += state => OnAnimationComplete?.Invoke(state.Name);
        }

        /// <summary>
        /// Initialize the animator with a skeleton
        /// </summary>
        public void SetSkeleton(Skeleton skeleton)
        {
            Skeleton = skeleton?.Clone();
            if (Skeleton != null)
            {
                Skeleton.ResetToBindPose();
                boneMatrices = Skeleton.GetFinalTransforms();
            }
            else
                boneMatrices = null;
        }

        /// <summary>
        /// Create and initialize a state machine
        /// </summary>
        public AnimationStateMachine CreateStateMachine()
        {
            StateMachine = new AnimationStateMachine(Controller);
            StateMachine.StateChanged += stateName => OnAnimationStarted?.Invoke(stateName);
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
            Skeleton?.ResetToBindPose();
            if (Skeleton != null)
                boneMatrices = Skeleton.GetFinalTransforms();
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
                throw new InvalidOperationException("A skeleton must be assigned before attaching an object to a bone.");
            if (obj == null)
                throw new ArgumentNullException(nameof(obj));
            if (GameObject == null)
                throw new InvalidOperationException("Animator must be attached to a GameObject before attaching bone objects.");
            if (Skeleton.GetBone(boneName) == null)
                throw new ArgumentException($"Bone '{boneName}' was not found in the skeleton.", nameof(boneName));
            if (ReferenceEquals(obj, GameObject))
                throw new ArgumentException("Animator cannot attach its own GameObject to a bone.", nameof(obj));

            obj.Transform.SetParent(GameObject.Transform);
            boneAttachments.RemoveAll(attachment => ReferenceEquals(attachment.Object, obj));
            boneAttachments.Add((boneName, obj));
        }

        public void Start()
        {
            if (_hasStarted)
                return;
            _hasStarted = true;

            if (UseStateMachine && StateMachine != null)
            {
                StateMachine.Start();
            }
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            if (Skeleton == null)
                return;

            if (!float.IsFinite(Speed))
                throw new InvalidOperationException("Animator speed must be finite.");
            float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds * Speed;
            if (!float.IsFinite(deltaTime) || deltaTime < 0f)
                throw new ArgumentOutOfRangeException(nameof(gameTime), "Elapsed time must be finite and non-negative.");

            if (UseStateMachine && StateMachine != null)
            {
                StateMachine.Update(deltaTime);
            }
            else
            {
                Controller.Update(deltaTime);
            }

            IReadOnlyDictionary<string, BoneTransform> bindPose = GetBindPose();
            currentPose = Controller.Sample(bindPose);
            if (UseBlender)
                currentPose = Blender.BlendLayers(currentPose, bindPose);

            // Apply the pose to the skeleton
            if (currentPose.Count > 0)
            {
                Skeleton.UpdateWithAnimation(currentPose);
                boneMatrices = Skeleton.GetFinalTransforms();
            }
            else
            {
                Skeleton.ResetToBindPose();
                boneMatrices = Skeleton.GetFinalTransforms();
            }

            LateUpdate(gameTime);
        }

        public void LateUpdate(GameTime gameTime)
        {
            if (Skeleton == null)
                return;

            foreach ((string boneName, GameObject attachedObject) in boneAttachments)
            {
                Matrix boneTransform = Skeleton.GetBoneWorldTransform(boneName);
                boneTransform.Decompose(out Vector3 scale, out Quaternion rotation, out Vector3 position);
                attachedObject.Transform.Position = position;
                attachedObject.Transform.Rotation = rotation;
                attachedObject.Transform.Scale = scale;
            }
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
            Speed = speed;
        }

        private IReadOnlyDictionary<string, BoneTransform> GetBindPose()
        {
            var pose = new Dictionary<string, BoneTransform>();
            foreach (Bone bone in Skeleton.GetBones())
            {
                if (!bone.BindLocalTransform.Decompose(out Vector3 scale, out Quaternion rotation, out Vector3 position))
                    throw new InvalidOperationException($"Bind transform for bone '{bone.Name}' cannot be decomposed.");

                pose.Add(bone.Name, new BoneTransform
                {
                    Position = position,
                    Rotation = rotation,
                    Scale = scale
                });
            }

            return pose;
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
