using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Mono3DGameEngine.Animation
{
    /// <summary>
    /// Represents a skeletal hierarchy for animation
    /// </summary>
    public class Skeleton
    {
        public string Name { get; set; }
        private List<Bone> bones;
        private Dictionary<string, int> boneNameToIndex;
        private Matrix[] boneTransforms;
        private Matrix[] finalTransforms;

        public int BoneCount => bones.Count;

        public Skeleton(string name)
        {
            Name = name;
            bones = new List<Bone>();
            boneNameToIndex = new Dictionary<string, int>();
        }

        /// <summary>
        /// Add a bone to the skeleton
        /// </summary>
        public Bone AddBone(string name, int parentIndex = -1)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Bone name cannot be empty.", nameof(name));
            if (boneNameToIndex.ContainsKey(name))
                throw new ArgumentException($"A bone named '{name}' already exists.", nameof(name));
            if (parentIndex < -1 || parentIndex >= bones.Count)
                throw new ArgumentOutOfRangeException(nameof(parentIndex), "Parent must refer to an earlier bone or be -1 for a root bone.");

            var bone = new Bone
            {
                Name = name,
                Index = bones.Count,
                ParentIndex = parentIndex,
                LocalTransform = Matrix.Identity,
                BindLocalTransform = Matrix.Identity,
                InverseBindPose = Matrix.Identity
            };

            bones.Add(bone);
            boneNameToIndex[name] = bone.Index;

            // Resize arrays
            boneTransforms = new Matrix[bones.Count];
            finalTransforms = new Matrix[bones.Count];
            ComputeFinalTransforms();

            return bone;
        }

        /// <summary>
        /// Get a bone by name
        /// </summary>
        public Bone GetBone(string name)
        {
            if (boneNameToIndex.TryGetValue(name, out int index))
                return bones[index];
            return null;
        }

        /// <summary>
        /// Get a bone by index
        /// </summary>
        public Bone GetBone(int index)
        {
            if (index >= 0 && index < bones.Count)
                return bones[index];
            return null;
        }

        /// <summary>
        /// Get all bones
        /// </summary>
        public IReadOnlyList<Bone> GetBones()
        {
            return bones.AsReadOnly();
        }

        /// <summary>
        /// Set the bind pose (rest pose) of the skeleton
        /// </summary>
        public void SetBindPose(Dictionary<string, Matrix> bindPoseTransforms)
        {
            if (bindPoseTransforms == null)
                throw new ArgumentNullException(nameof(bindPoseTransforms));

            foreach (var kvp in bindPoseTransforms)
            {
                var bone = GetBone(kvp.Key);
                if (bone == null)
                    throw new ArgumentException($"Bone '{kvp.Key}' was not found in the skeleton.", nameof(bindPoseTransforms));

                bone.LocalTransform = kvp.Value;
                bone.BindLocalTransform = kvp.Value;
            }

            ComputeBindPoseInverses();
            ComputeFinalTransforms();
        }

        /// <summary>
        /// Update skeleton with animation data
        /// </summary>
        public void UpdateWithAnimation(Dictionary<string, BoneTransform> animationData)
        {
            if (animationData == null)
                throw new ArgumentNullException(nameof(animationData));

            foreach (Bone bone in bones)
                bone.LocalTransform = bone.BindLocalTransform;

            // Apply animation data to bones
            foreach (var kvp in animationData)
            {
                var bone = GetBone(kvp.Key);
                if (bone != null)
                {
                    bone.LocalTransform = kvp.Value.ToMatrix();
                }
                else
                {
                    throw new ArgumentException($"Bone '{kvp.Key}' was not found in the skeleton.", nameof(animationData));
                }
            }

            ComputeFinalTransforms();
        }

        private void ComputeBindPoseInverses()
        {
            var bindWorldTransforms = new Matrix[bones.Count];
            for (int i = 0; i < bones.Count; i++)
            {
                Bone bone = bones[i];
                bindWorldTransforms[i] = bone.ParentIndex == -1
                    ? bone.BindLocalTransform
                    : bone.BindLocalTransform * bindWorldTransforms[bone.ParentIndex];

                float determinant = bindWorldTransforms[i].Determinant();
                if (!float.IsFinite(determinant) || Math.Abs(determinant) < 1e-8f)
                    throw new ArgumentException($"Bind transform for bone '{bone.Name}' must be invertible.");

                bone.InverseBindPose = Matrix.Invert(bindWorldTransforms[i]);
            }
        }

        /// <summary>
        /// Compute final world-space transforms for all bones
        /// </summary>
        private void ComputeFinalTransforms()
        {
            // First pass: compute world transforms
            for (int i = 0; i < bones.Count; i++)
            {
                var bone = bones[i];
                
                if (bone.ParentIndex == -1)
                {
                    boneTransforms[i] = bone.LocalTransform;
                }
                else
                {
                    boneTransforms[i] = bone.LocalTransform * boneTransforms[bone.ParentIndex];
                }
            }

            // Second pass: apply inverse bind pose
            for (int i = 0; i < bones.Count; i++)
            {
                finalTransforms[i] = bones[i].InverseBindPose * boneTransforms[i];
            }
        }

        /// <summary>
        /// Get the final transforms for rendering (in bind pose space)
        /// </summary>
        public Matrix[] GetFinalTransforms()
        {
            return finalTransforms;
        }

        /// <summary>
        /// Get the world transform of a specific bone
        /// </summary>
        public Matrix GetBoneWorldTransform(string boneName)
        {
            if (boneNameToIndex.TryGetValue(boneName, out int index))
                return boneTransforms[index];
            return Matrix.Identity;
        }

        /// <summary>
        /// Reset skeleton to bind pose
        /// </summary>
        public void ResetToBindPose()
        {
            for (int i = 0; i < bones.Count; i++)
            {
                bones[i].LocalTransform = bones[i].BindLocalTransform;
            }
            ComputeFinalTransforms();
        }

        /// <summary>
        /// Clone the skeleton
        /// </summary>
        public Skeleton Clone()
        {
            var clone = new Skeleton(Name);
            
            foreach (var bone in bones)
            {
                var clonedBone = clone.AddBone(bone.Name, bone.ParentIndex);
                clonedBone.LocalTransform = bone.LocalTransform;
                clonedBone.BindLocalTransform = bone.BindLocalTransform;
                clonedBone.InverseBindPose = bone.InverseBindPose;
            }

            clone.ComputeFinalTransforms();
            return clone;
        }
    }

    /// <summary>
    /// Represents a single bone in a skeleton
    /// </summary>
    public class Bone
    {
        public string Name { get; set; }
        public int Index { get; set; }
        public int ParentIndex { get; set; }
        public Matrix LocalTransform { get; set; }
        public Matrix BindLocalTransform { get; set; }
        public Matrix InverseBindPose { get; set; }

        /// <summary>
        /// Check if this bone has a parent
        /// </summary>
        public bool HasParent => ParentIndex >= 0;

        /// <summary>
        /// Decompose the local transform
        /// </summary>
        public void GetLocalTransform(out Vector3 position, out Quaternion rotation, out Vector3 scale)
        {
            LocalTransform.Decompose(out scale, out rotation, out position);
        }

        /// <summary>
        /// Set the local transform from components
        /// </summary>
        public void SetLocalTransform(Vector3 position, Quaternion rotation, Vector3 scale)
        {
            LocalTransform = Matrix.CreateScale(scale) * 
                           Matrix.CreateFromQuaternion(rotation) * 
                           Matrix.CreateTranslation(position);
        }
    }
}
