using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;

namespace Mono3DGameEngine.Animation
{
    /// <summary>
    /// Utility class for creating and managing animations
    /// </summary>
    public static class AnimationUtils
    {
        /// <summary>
        /// Create a simple procedural animation clip
        /// </summary>
        public static AnimationClip CreateProceduralClip(string name, float duration, 
            Func<float, Dictionary<string, BoneTransform>> generatorFunc)
        {
            var clip = new AnimationClip(name);
            
            // Sample the generator function at regular intervals
            int sampleCount = (int)(duration * 30f); // 30 fps
            
            for (int i = 0; i <= sampleCount; i++)
            {
                float time = (i / (float)sampleCount) * duration;
                var transforms = generatorFunc(time);

                foreach (var kvp in transforms)
                {
                    var boneAnim = clip.GetBoneAnimation(kvp.Key) ?? new BoneAnimation();
                    boneAnim.AddPositionKeyframe(time, kvp.Value.Position);
                    boneAnim.AddRotationKeyframe(time, kvp.Value.Rotation);
                    boneAnim.AddScaleKeyframe(time, kvp.Value.Scale);
                    clip.AddBoneAnimation(kvp.Key, boneAnim);
                }
            }

            return clip;
        }

        /// <summary>
        /// Create a simple rotation animation
        /// </summary>
        public static AnimationClip CreateRotationAnimation(string boneName, Vector3 axis, float angle, float duration)
        {
            var clip = new AnimationClip($"Rotate_{boneName}");
            var boneAnim = new BoneAnimation();

            int steps = 30;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float time = t * duration;
                float currentAngle = MathHelper.Lerp(0, angle, t);
                
                var rotation = Quaternion.CreateFromAxisAngle(axis, currentAngle);
                boneAnim.AddRotationKeyframe(time, rotation);
            }

            clip.AddBoneAnimation(boneName, boneAnim);
            return clip;
        }

        /// <summary>
        /// Create a simple position animation
        /// </summary>
        public static AnimationClip CreatePositionAnimation(string boneName, Vector3 from, Vector3 to, float duration)
        {
            var clip = new AnimationClip($"Move_{boneName}");
            var boneAnim = new BoneAnimation();

            boneAnim.AddPositionKeyframe(0f, from);
            boneAnim.AddPositionKeyframe(duration, to);

            clip.AddBoneAnimation(boneName, boneAnim);
            return clip;
        }

        /// <summary>
        /// Create a simple scale animation
        /// </summary>
        public static AnimationClip CreateScaleAnimation(string boneName, Vector3 from, Vector3 to, float duration)
        {
            var clip = new AnimationClip($"Scale_{boneName}");
            var boneAnim = new BoneAnimation();

            boneAnim.AddScaleKeyframe(0f, from);
            boneAnim.AddScaleKeyframe(duration, to);

            clip.AddBoneAnimation(boneName, boneAnim);
            return clip;
        }

        /// <summary>
        /// Create a breathing/idle animation
        /// </summary>
        public static AnimationClip CreateBreathingAnimation(string boneName, float intensity = 0.1f, float duration = 2f)
        {
            return CreateProceduralClip("Breathing", duration, time =>
            {
                float t = time / duration;
                float breathe = (float)Math.Sin(t * MathHelper.TwoPi) * intensity;
                
                return new Dictionary<string, BoneTransform>
                {
                    [boneName] = new BoneTransform
                    {
                        Position = Vector3.Zero,
                        Rotation = Quaternion.Identity,
                        Scale = new Vector3(1f, 1f + breathe, 1f)
                    }
                };
            });
        }

        /// <summary>
        /// Create a simple walk cycle animation
        /// </summary>
        public static AnimationClip CreateWalkCycle(string leftLeg, string rightLeg, float duration = 1f)
        {
            return CreateProceduralClip("Walk", duration, time =>
            {
                float t = time / duration;
                float leftPhase = (float)Math.Sin(t * MathHelper.TwoPi);
                float rightPhase = (float)Math.Sin((t + 0.5f) * MathHelper.TwoPi);

                return new Dictionary<string, BoneTransform>
                {
                    [leftLeg] = new BoneTransform
                    {
                        Position = Vector3.Zero,
                        Rotation = Quaternion.CreateFromAxisAngle(Vector3.Right, leftPhase * 0.5f),
                        Scale = Vector3.One
                    },
                    [rightLeg] = new BoneTransform
                    {
                        Position = Vector3.Zero,
                        Rotation = Quaternion.CreateFromAxisAngle(Vector3.Right, rightPhase * 0.5f),
                        Scale = Vector3.One
                    }
                };
            });
        }

        /// <summary>
        /// Reverse an animation clip
        /// </summary>
        public static AnimationClip ReverseClip(AnimationClip original)
        {
            var reversed = new AnimationClip($"{original.Name}_Reversed");
            reversed.IsLooping = original.IsLooping;

            foreach (var boneName in original.GetBoneNames())
            {
                var originalBone = original.GetBoneAnimation(boneName);
                var reversedBone = new BoneAnimation();

                // Sample the original animation and reverse the time
                int sampleCount = (int)(original.Duration * original.FrameRate);
                
                for (int i = 0; i <= sampleCount; i++)
                {
                    float originalTime = (i / (float)sampleCount) * original.Duration;
                    float reversedTime = original.Duration - originalTime;
                    
                    var transform = originalBone.Sample(originalTime);
                    reversedBone.AddPositionKeyframe(reversedTime, transform.Position);
                    reversedBone.AddRotationKeyframe(reversedTime, transform.Rotation);
                    reversedBone.AddScaleKeyframe(reversedTime, transform.Scale);
                }

                reversed.AddBoneAnimation(boneName, reversedBone);
            }

            return reversed;
        }

        /// <summary>
        /// Merge multiple animation clips into one
        /// </summary>
        public static AnimationClip MergeClips(string name, params AnimationClip[] clips)
        {
            if (clips.Length == 0)
                return new AnimationClip(name);

            var merged = new AnimationClip(name);
            float currentTime = 0f;

            foreach (var clip in clips)
            {
                foreach (var boneName in clip.GetBoneNames())
                {
                    var boneAnim = clip.GetBoneAnimation(boneName);
                    var mergedBone = merged.GetBoneAnimation(boneName) ?? new BoneAnimation();

                    // Sample and offset the animation
                    int sampleCount = (int)(clip.Duration * clip.FrameRate);
                    
                    for (int i = 0; i <= sampleCount; i++)
                    {
                        float localTime = (i / (float)sampleCount) * clip.Duration;
                        float globalTime = currentTime + localTime;
                        
                        var transform = boneAnim.Sample(localTime);
                        mergedBone.AddPositionKeyframe(globalTime, transform.Position);
                        mergedBone.AddRotationKeyframe(globalTime, transform.Rotation);
                        mergedBone.AddScaleKeyframe(globalTime, transform.Scale);
                    }

                    merged.AddBoneAnimation(boneName, mergedBone);
                }

                currentTime += clip.Duration;
            }

            return merged;
        }

        /// <summary>
        /// Extract a portion of an animation clip
        /// </summary>
        public static AnimationClip ExtractClip(AnimationClip original, float startTime, float endTime, string newName = null)
        {
            var extracted = new AnimationClip(newName ?? $"{original.Name}_Extract");
            extracted.IsLooping = original.IsLooping;
            
            float duration = endTime - startTime;

            foreach (var boneName in original.GetBoneNames())
            {
                var originalBone = original.GetBoneAnimation(boneName);
                var extractedBone = new BoneAnimation();

                int sampleCount = (int)(duration * original.FrameRate);
                
                for (int i = 0; i <= sampleCount; i++)
                {
                    float localTime = (i / (float)sampleCount) * duration;
                    float originalTime = startTime + localTime;
                    
                    var transform = originalBone.Sample(originalTime);
                    extractedBone.AddPositionKeyframe(localTime, transform.Position);
                    extractedBone.AddRotationKeyframe(localTime, transform.Rotation);
                    extractedBone.AddScaleKeyframe(localTime, transform.Scale);
                }

                extracted.AddBoneAnimation(boneName, extractedBone);
            }

            return extracted;
        }

        /// <summary>
        /// Create a simple humanoid skeleton
        /// </summary>
        public static Skeleton CreateHumanoidSkeleton()
        {
            var skeleton = new Skeleton("Humanoid");

            // Root
            var root = skeleton.AddBone("Root");
            var hips = skeleton.AddBone("Hips", root.Index);

            // Spine
            var spine = skeleton.AddBone("Spine", hips.Index);
            var chest = skeleton.AddBone("Chest", spine.Index);
            var neck = skeleton.AddBone("Neck", chest.Index);
            var head = skeleton.AddBone("Head", neck.Index);

            // Left Arm
            var leftShoulder = skeleton.AddBone("LeftShoulder", chest.Index);
            var leftUpperArm = skeleton.AddBone("LeftUpperArm", leftShoulder.Index);
            var leftLowerArm = skeleton.AddBone("LeftLowerArm", leftUpperArm.Index);
            var leftHand = skeleton.AddBone("LeftHand", leftLowerArm.Index);

            // Right Arm
            var rightShoulder = skeleton.AddBone("RightShoulder", chest.Index);
            var rightUpperArm = skeleton.AddBone("RightUpperArm", rightShoulder.Index);
            var rightLowerArm = skeleton.AddBone("RightLowerArm", rightUpperArm.Index);
            var rightHand = skeleton.AddBone("RightHand", rightLowerArm.Index);

            // Left Leg
            var leftUpperLeg = skeleton.AddBone("LeftUpperLeg", hips.Index);
            var leftLowerLeg = skeleton.AddBone("LeftLowerLeg", leftUpperLeg.Index);
            var leftFoot = skeleton.AddBone("LeftFoot", leftLowerLeg.Index);

            // Right Leg
            var rightUpperLeg = skeleton.AddBone("RightUpperLeg", hips.Index);
            var rightLowerLeg = skeleton.AddBone("RightLowerLeg", rightUpperLeg.Index);
            var rightFoot = skeleton.AddBone("RightFoot", rightLowerLeg.Index);

            return skeleton;
        }

        /// <summary>
        /// Retarget an animation from one skeleton to another
        /// </summary>
        public static AnimationClip RetargetAnimation(AnimationClip original, Skeleton sourceSkeleton, Skeleton targetSkeleton)
        {
            var retargeted = new AnimationClip($"{original.Name}_Retargeted");
            retargeted.IsLooping = original.IsLooping;

            foreach (var boneName in original.GetBoneNames())
            {
                // Only retarget bones that exist in both skeletons
                if (targetSkeleton.GetBone(boneName) != null)
                {
                    var originalBone = original.GetBoneAnimation(boneName);
                    retargeted.AddBoneAnimation(boneName, originalBone);
                }
            }

            return retargeted;
        }

        /// <summary>
        /// Create a look-at rotation for a bone
        /// </summary>
        public static Quaternion CreateLookAtRotation(Vector3 forward, Vector3 up)
        {
            if (forward.LengthSquared() < 0.0001f)
                return Quaternion.Identity;

            forward.Normalize();
            Vector3 right = Vector3.Cross(up, forward);
            
            if (right.LengthSquared() < 0.0001f)
                return Quaternion.Identity;
                
            right.Normalize();
            up = Vector3.Cross(forward, right);

            Matrix rotationMatrix = new Matrix
            {
                M11 = right.X, M12 = right.Y, M13 = right.Z, M14 = 0,
                M21 = up.X, M22 = up.Y, M23 = up.Z, M24 = 0,
                M31 = forward.X, M32 = forward.Y, M33 = forward.Z, M34 = 0,
                M41 = 0, M42 = 0, M43 = 0, M44 = 1
            };

            return Quaternion.CreateFromRotationMatrix(rotationMatrix);
        }
    }

    /// <summary>
    /// Helper for creating animation curves/easing
    /// </summary>
    public static class AnimationCurves
    {
        public static float Linear(float t) => t;
        
        public static float EaseInQuad(float t) => t * t;
        
        public static float EaseOutQuad(float t) => t * (2f - t);
        
        public static float EaseInOutQuad(float t) => 
            t < 0.5f ? 2f * t * t : -1f + (4f - 2f * t) * t;
        
        public static float EaseInCubic(float t) => t * t * t;
        
        public static float EaseOutCubic(float t) => 
            (--t) * t * t + 1f;
        
        public static float EaseInOutCubic(float t) => 
            t < 0.5f ? 4f * t * t * t : (t - 1f) * (2f * t - 2f) * (2f * t - 2f) + 1f;
        
        public static float EaseInSine(float t) => 
            1f - (float)Math.Cos(t * MathHelper.PiOver2);
        
        public static float EaseOutSine(float t) => 
            (float)Math.Sin(t * MathHelper.PiOver2);
        
        public static float EaseInOutSine(float t) => 
            -0.5f * ((float)Math.Cos(MathHelper.Pi * t) - 1f);
        
        public static float Bounce(float t)
        {
            if (t < 1f / 2.75f)
                return 7.5625f * t * t;
            else if (t < 2f / 2.75f)
                return 7.5625f * (t -= 1.5f / 2.75f) * t + 0.75f;
            else if (t < 2.5f / 2.75f)
                return 7.5625f * (t -= 2.25f / 2.75f) * t + 0.9375f;
            else
                return 7.5625f * (t -= 2.625f / 2.75f) * t + 0.984375f;
        }

        public static float Elastic(float t)
        {
            if (t == 0f || t == 1f)
                return t;
            
            return (float)Math.Pow(2, -10 * t) * (float)Math.Sin((t - 0.1f) * (2f * MathHelper.Pi) / 0.4f) + 1f;
        }
    }
}
