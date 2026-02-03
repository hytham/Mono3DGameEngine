using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Mono3DGameEngine.Animation
{
    /// <summary>
    /// Advanced animation blending system
    /// </summary>
    public class AnimationBlender
    {
        private List<BlendLayer> layers;
        private Dictionary<string, float> blendWeights;

        public AnimationBlender()
        {
            layers = new List<BlendLayer>();
            blendWeights = new Dictionary<string, float>();
        }

        /// <summary>
        /// Add a blend layer
        /// </summary>
        public BlendLayer AddLayer(string name, float weight = 1f)
        {
            var layer = new BlendLayer(name, weight);
            layers.Add(layer);
            return layer;
        }

        /// <summary>
        /// Set the weight of a blend layer
        /// </summary>
        public void SetLayerWeight(string layerName, float weight)
        {
            var layer = layers.FirstOrDefault(l => l.Name == layerName);
            if (layer != null)
                layer.Weight = Math.Clamp(weight, 0f, 1f);
        }

        /// <summary>
        /// Set a blend weight for a specific parameter
        /// </summary>
        public void SetBlendWeight(string parameter, float weight)
        {
            blendWeights[parameter] = Math.Clamp(weight, 0f, 1f);
        }

        /// <summary>
        /// Get a blend weight
        /// </summary>
        public float GetBlendWeight(string parameter)
        {
            return blendWeights.TryGetValue(parameter, out float weight) ? weight : 0f;
        }

        /// <summary>
        /// Blend multiple animation samples
        /// </summary>
        public Dictionary<string, BoneTransform> Blend(params (Dictionary<string, BoneTransform> sample, float weight)[] samples)
        {
            if (samples.Length == 0)
                return new Dictionary<string, BoneTransform>();

            if (samples.Length == 1)
                return samples[0].sample;

            var result = new Dictionary<string, BoneTransform>();
            
            // Get all unique bone names
            var allBones = samples
                .SelectMany(s => s.sample.Keys)
                .Distinct();

            // Normalize weights
            float totalWeight = samples.Sum(s => s.weight);
            if (totalWeight == 0)
                totalWeight = 1f;

            foreach (var boneName in allBones)
            {
                BoneTransform blendedTransform = BoneTransform.Identity;
                float accumulatedWeight = 0f;

                foreach (var (sample, weight) in samples)
                {
                    if (sample.TryGetValue(boneName, out var transform))
                    {
                        float normalizedWeight = weight / totalWeight;
                        
                        if (accumulatedWeight == 0f)
                        {
                            blendedTransform = transform;
                        }
                        else
                        {
                            float blendFactor = normalizedWeight / (accumulatedWeight + normalizedWeight);
                            blendedTransform = BoneTransform.Blend(blendedTransform, transform, blendFactor);
                        }
                        
                        accumulatedWeight += normalizedWeight;
                    }
                }

                result[boneName] = blendedTransform;
            }

            return result;
        }

        /// <summary>
        /// Perform layered blending
        /// </summary>
        public Dictionary<string, BoneTransform> BlendLayers()
        {
            var activeLayers = layers.Where(l => l.Weight > 0f && l.IsActive).ToList();
            
            if (activeLayers.Count == 0)
                return new Dictionary<string, BoneTransform>();

            var samples = activeLayers
                .Select(l => (l.CurrentSample, l.Weight))
                .ToArray();

            return Blend(samples);
        }

        /// <summary>
        /// Clear all layers
        /// </summary>
        public void ClearLayers()
        {
            layers.Clear();
        }

        /// <summary>
        /// Get a layer by name
        /// </summary>
        public BlendLayer GetLayer(string name)
        {
            return layers.FirstOrDefault(l => l.Name == name);
        }
    }

    /// <summary>
    /// A single blend layer
    /// </summary>
    public class BlendLayer
    {
        public string Name { get; set; }
        public float Weight { get; set; }
        public bool IsActive { get; set; }
        public Dictionary<string, BoneTransform> CurrentSample { get; set; }
        public BlendMode BlendMode { get; set; }
        public List<string> MaskedBones { get; private set; }

        public BlendLayer(string name, float weight = 1f)
        {
            Name = name;
            Weight = weight;
            IsActive = true;
            CurrentSample = new Dictionary<string, BoneTransform>();
            BlendMode = BlendMode.Override;
            MaskedBones = new List<string>();
        }

        /// <summary>
        /// Set the current animation sample for this layer
        /// </summary>
        public void SetSample(Dictionary<string, BoneTransform> sample)
        {
            CurrentSample = sample;
        }

        /// <summary>
        /// Add a bone to the mask (only affect these bones)
        /// </summary>
        public void AddBoneToMask(string boneName)
        {
            if (!MaskedBones.Contains(boneName))
                MaskedBones.Add(boneName);
        }

        /// <summary>
        /// Clear the bone mask
        /// </summary>
        public void ClearMask()
        {
            MaskedBones.Clear();
        }

        /// <summary>
        /// Check if a bone is masked
        /// </summary>
        public bool IsBoneMasked(string boneName)
        {
            return MaskedBones.Count == 0 || MaskedBones.Contains(boneName);
        }
    }

    /// <summary>
    /// 1D blend space for blending between animations based on a single parameter
    /// </summary>
    public class BlendSpace1D
    {
        private List<BlendSample> samples;
        private string parameterName;

        public BlendSpace1D(string parameterName)
        {
            this.parameterName = parameterName;
            samples = new List<BlendSample>();
        }

        /// <summary>
        /// Add a sample to the blend space
        /// </summary>
        public void AddSample(float position, AnimationClip clip)
        {
            samples.Add(new BlendSample { Position = position, Clip = clip });
            samples = samples.OrderBy(s => s.Position).ToList();
        }

        /// <summary>
        /// Sample the blend space at a specific parameter value
        /// </summary>
        public Dictionary<string, BoneTransform> Sample(float parameterValue, float time)
        {
            if (samples.Count == 0)
                return new Dictionary<string, BoneTransform>();

            if (samples.Count == 1)
                return samples[0].Clip.Sample(time);

            // Find surrounding samples
            BlendSample lower = samples[0];
            BlendSample upper = samples[^1];

            for (int i = 0; i < samples.Count - 1; i++)
            {
                if (parameterValue >= samples[i].Position && parameterValue <= samples[i + 1].Position)
                {
                    lower = samples[i];
                    upper = samples[i + 1];
                    break;
                }
            }

            // Calculate blend weight
            float range = upper.Position - lower.Position;
            float weight = range > 0 ? (parameterValue - lower.Position) / range : 0f;

            // Blend the two samples
            var sampleA = lower.Clip.Sample(time);
            var sampleB = upper.Clip.Sample(time);

            var result = new Dictionary<string, BoneTransform>();
            var allBones = sampleA.Keys.Union(sampleB.Keys);

            foreach (var boneName in allBones)
            {
                var transformA = sampleA.ContainsKey(boneName) ? sampleA[boneName] : BoneTransform.Identity;
                var transformB = sampleB.ContainsKey(boneName) ? sampleB[boneName] : BoneTransform.Identity;
                result[boneName] = BoneTransform.Blend(transformA, transformB, weight);
            }

            return result;
        }

        private struct BlendSample
        {
            public float Position;
            public AnimationClip Clip;
        }
    }

    /// <summary>
    /// 2D blend space for blending between animations based on two parameters
    /// </summary>
    public class BlendSpace2D
    {
        private List<BlendSample2D> samples;
        private string parameterX;
        private string parameterY;

        public BlendSpace2D(string parameterX, string parameterY)
        {
            this.parameterX = parameterX;
            this.parameterY = parameterY;
            samples = new List<BlendSample2D>();
        }

        /// <summary>
        /// Add a sample to the 2D blend space
        /// </summary>
        public void AddSample(Vector2 position, AnimationClip clip)
        {
            samples.Add(new BlendSample2D { Position = position, Clip = clip });
        }

        /// <summary>
        /// Sample the blend space at specific parameter values
        /// </summary>
        public Dictionary<string, BoneTransform> Sample(Vector2 parameters, float time)
        {
            if (samples.Count == 0)
                return new Dictionary<string, BoneTransform>();

            if (samples.Count == 1)
                return samples[0].Clip.Sample(time);

            // Find the 3 closest samples for triangular blending
            var sortedByDistance = samples
                .Select(s => new { Sample = s, Distance = Vector2.Distance(s.Position, parameters) })
                .OrderBy(x => x.Distance)
                .Take(3)
                .ToList();

            if (sortedByDistance.Count == 1)
                return sortedByDistance[0].Sample.Clip.Sample(time);

            // Calculate weights using inverse distance
            float totalInverseDistance = 0f;
            var weights = new List<float>();

            foreach (var item in sortedByDistance)
            {
                float weight = item.Distance < 0.001f ? 1000f : 1f / item.Distance;
                weights.Add(weight);
                totalInverseDistance += weight;
            }

            // Normalize weights
            for (int i = 0; i < weights.Count; i++)
            {
                weights[i] /= totalInverseDistance;
            }

            // Blend samples
            var result = new Dictionary<string, BoneTransform>();
            var allBones = sortedByDistance
                .SelectMany(x => x.Sample.Clip.Sample(time).Keys)
                .Distinct();

            foreach (var boneName in allBones)
            {
                BoneTransform blendedTransform = BoneTransform.Identity;
                float accumulatedWeight = 0f;

                for (int i = 0; i < sortedByDistance.Count; i++)
                {
                    var sample = sortedByDistance[i].Sample.Clip.Sample(time);
                    if (sample.TryGetValue(boneName, out var transform))
                    {
                        if (accumulatedWeight == 0f)
                        {
                            blendedTransform = transform;
                        }
                        else
                        {
                            float blendFactor = weights[i] / (accumulatedWeight + weights[i]);
                            blendedTransform = BoneTransform.Blend(blendedTransform, transform, blendFactor);
                        }
                        accumulatedWeight += weights[i];
                    }
                }

                result[boneName] = blendedTransform;
            }

            return result;
        }

        private struct BlendSample2D
        {
            public Vector2 Position;
            public AnimationClip Clip;
        }
    }

    /// <summary>
    /// Blend modes for animation layers
    /// </summary>
    public enum BlendMode
    {
        Override,    // Completely override lower layers
        Additive,    // Add to lower layers
        Multiply     // Multiply with lower layers
    }
}
