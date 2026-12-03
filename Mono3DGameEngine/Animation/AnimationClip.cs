using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Mono3DGameEngine.Animation
{
    /// <summary>
    /// Represents a single animation clip with keyframe data
    /// </summary>
    public class AnimationClip
    {
        private string _name;
        private float _frameRate = 30f;

        public string Name
        {
            get => _name;
            set => _name = string.IsNullOrWhiteSpace(value)
                ? throw new ArgumentException("Animation clip name cannot be empty.", nameof(value))
                : value;
        }
        public float Duration { get; private set; }
        public bool IsLooping { get; set; }
        public float FrameRate
        {
            get => _frameRate;
            set
            {
                if (!float.IsFinite(value) || value <= 0f)
                    throw new ArgumentOutOfRangeException(nameof(value), "Frame rate must be finite and greater than zero.");
                _frameRate = value;
            }
        }
        
        private Dictionary<string, BoneAnimation> boneAnimations;

        public AnimationClip(string name)
        {
            Name = name;
            boneAnimations = new Dictionary<string, BoneAnimation>();
            IsLooping = true;
        }

        /// <summary>
        /// Add animation data for a specific bone
        /// </summary>
        public void AddBoneAnimation(string boneName, BoneAnimation animation)
        {
            if (string.IsNullOrWhiteSpace(boneName))
                throw new ArgumentException("Bone name cannot be empty.", nameof(boneName));
            if (animation == null)
                throw new ArgumentNullException(nameof(animation));

            boneAnimations[boneName] = animation;
            UpdateDuration();
        }

        /// <summary>
        /// Get animation data for a specific bone
        /// </summary>
        public BoneAnimation GetBoneAnimation(string boneName)
        {
            return boneAnimations.TryGetValue(boneName, out var anim) ? anim : null;
        }

        /// <summary>
        /// Get all bone names in this animation
        /// </summary>
        public IEnumerable<string> GetBoneNames()
        {
            return boneAnimations.Keys;
        }

        private void UpdateDuration()
        {
            Duration = boneAnimations.Count == 0 ? 0f : boneAnimations.Values.Max(a => a.GetDuration());
        }

        /// <summary>
        /// Sample the animation at a specific time
        /// </summary>
        public Dictionary<string, BoneTransform> Sample(float time)
        {
            return Sample(time, null);
        }

        public Dictionary<string, BoneTransform> Sample(
            float time,
            IReadOnlyDictionary<string, BoneTransform> defaultPose)
        {
            if (!float.IsFinite(time))
                throw new ArgumentOutOfRangeException(nameof(time), "Sample time must be finite.");

            var result = new Dictionary<string, BoneTransform>();
            if (time < 0f)
                time = 0f;

            if (Duration > 0f)
            {
                if (IsLooping && time >= Duration)
                    time %= Duration;
                else if (time > Duration)
                    time = Duration;
            }

            foreach (var kvp in boneAnimations)
            {
                BoneTransform defaultTransform = defaultPose != null && defaultPose.TryGetValue(kvp.Key, out BoneTransform pose)
                    ? pose
                    : BoneTransform.Identity;
                result[kvp.Key] = kvp.Value.Sample(time, defaultTransform);
            }

            return result;
        }
    }

    /// <summary>
    /// Animation data for a single bone
    /// </summary>
    public class BoneAnimation
    {
        private List<Keyframe<Vector3>> positionKeyframes;
        private List<Keyframe<Quaternion>> rotationKeyframes;
        private List<Keyframe<Vector3>> scaleKeyframes;

        public BoneAnimation()
        {
            positionKeyframes = new List<Keyframe<Vector3>>();
            rotationKeyframes = new List<Keyframe<Quaternion>>();
            scaleKeyframes = new List<Keyframe<Vector3>>();
        }

        public void AddPositionKeyframe(float time, Vector3 position)
        {
            ValidateTime(time);
            AddKeyframe(positionKeyframes, new Keyframe<Vector3>(time, position));
        }

        public void AddRotationKeyframe(float time, Quaternion rotation)
        {
            ValidateTime(time);
            float lengthSquared = rotation.LengthSquared();
            if (!float.IsFinite(lengthSquared) || lengthSquared <= 0f)
                throw new ArgumentOutOfRangeException(nameof(rotation), "Rotation must be a finite, non-zero quaternion.");
            AddKeyframe(rotationKeyframes, new Keyframe<Quaternion>(time, Quaternion.Normalize(rotation)));
        }

        public void AddScaleKeyframe(float time, Vector3 scale)
        {
            ValidateTime(time);
            AddKeyframe(scaleKeyframes, new Keyframe<Vector3>(time, scale));
        }

        private static void ValidateTime(float time)
        {
            if (!float.IsFinite(time) || time < 0f)
                throw new ArgumentOutOfRangeException(nameof(time), "Keyframe time must be finite and non-negative.");
        }

        private static void AddKeyframe<T>(List<Keyframe<T>> keyframes, Keyframe<T> keyframe)
        {
            int index = keyframes.FindIndex(existing => existing.Time >= keyframe.Time);
            if (index >= 0 && keyframes[index].Time == keyframe.Time)
                keyframes[index] = keyframe;
            else if (index >= 0)
                keyframes.Insert(index, keyframe);
            else
                keyframes.Add(keyframe);
        }

        public float GetDuration()
        {
            float maxTime = 0f;
            if (positionKeyframes.Any()) maxTime = Math.Max(maxTime, positionKeyframes.Max(k => k.Time));
            if (rotationKeyframes.Any()) maxTime = Math.Max(maxTime, rotationKeyframes.Max(k => k.Time));
            if (scaleKeyframes.Any()) maxTime = Math.Max(maxTime, scaleKeyframes.Max(k => k.Time));
            return maxTime;
        }

        /// <summary>
        /// Sample the bone transform at a specific time
        /// </summary>
        public BoneTransform Sample(float time)
        {
            return Sample(time, BoneTransform.Identity);
        }

        public BoneTransform Sample(float time, BoneTransform defaultTransform)
        {
            BoneTransform transform = defaultTransform;

            transform.Position = SampleVector3(positionKeyframes, time, defaultTransform.Position);
            transform.Rotation = SampleQuaternion(rotationKeyframes, time, defaultTransform.Rotation);
            transform.Scale = SampleVector3(scaleKeyframes, time, defaultTransform.Scale);

            return transform;
        }

        private Vector3 SampleVector3(List<Keyframe<Vector3>> keyframes, float time, Vector3 defaultValue)
        {
            if (keyframes.Count == 0)
                return defaultValue;

            if (keyframes.Count == 1 || time <= keyframes[0].Time)
                return keyframes[0].Value;

            if (time >= keyframes[^1].Time)
                return keyframes[^1].Value;

            // Find surrounding keyframes
            for (int i = 0; i < keyframes.Count - 1; i++)
            {
                if (time >= keyframes[i].Time && time <= keyframes[i + 1].Time)
                {
                    float t = (time - keyframes[i].Time) / (keyframes[i + 1].Time - keyframes[i].Time);
                    return Vector3.Lerp(keyframes[i].Value, keyframes[i + 1].Value, t);
                }
            }

            return defaultValue;
        }

        private Quaternion SampleQuaternion(List<Keyframe<Quaternion>> keyframes, float time, Quaternion defaultValue)
        {
            if (keyframes.Count == 0)
                return defaultValue;

            if (keyframes.Count == 1 || time <= keyframes[0].Time)
                return keyframes[0].Value;

            if (time >= keyframes[^1].Time)
                return keyframes[^1].Value;

            // Find surrounding keyframes
            for (int i = 0; i < keyframes.Count - 1; i++)
            {
                if (time >= keyframes[i].Time && time <= keyframes[i + 1].Time)
                {
                    float t = (time - keyframes[i].Time) / (keyframes[i + 1].Time - keyframes[i].Time);
                    return Quaternion.Slerp(keyframes[i].Value, keyframes[i + 1].Value, t);
                }
            }

            return defaultValue;
        }
    }

    /// <summary>
    /// A single keyframe in an animation
    /// </summary>
    public struct Keyframe<T>
    {
        public float Time { get; set; }
        public T Value { get; set; }

        public Keyframe(float time, T value)
        {
            Time = time;
            Value = value;
        }
    }

    /// <summary>
    /// Represents the transform of a bone at a specific time
    /// </summary>
    public struct BoneTransform
    {
        public Vector3 Position { get; set; }
        public Quaternion Rotation { get; set; }
        public Vector3 Scale { get; set; }

        public static BoneTransform Identity => new BoneTransform
        {
            Position = Vector3.Zero,
            Rotation = Quaternion.Identity,
            Scale = Vector3.One
        };

        public Matrix ToMatrix()
        {
            return Matrix.CreateScale(Scale) * 
                   Matrix.CreateFromQuaternion(Rotation) * 
                   Matrix.CreateTranslation(Position);
        }

        /// <summary>
        /// Blend between two bone transforms
        /// </summary>
        public static BoneTransform Blend(BoneTransform a, BoneTransform b, float weight)
        {
            weight = MathHelper.Clamp(weight, 0f, 1f);
            return new BoneTransform
            {
                Position = Vector3.Lerp(a.Position, b.Position, weight),
                Rotation = Quaternion.Slerp(a.Rotation, b.Rotation, weight),
                Scale = Vector3.Lerp(a.Scale, b.Scale, weight)
            };
        }
    }
}
