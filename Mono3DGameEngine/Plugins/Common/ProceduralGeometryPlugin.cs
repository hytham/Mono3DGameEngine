using Mono3DGameEngine.Plugins;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;

namespace Mono3DGameEngine.Plugins.Common
{
    /// <summary>
    /// Plugin for procedural geometry manipulation and effects.
    /// Allows real-time mesh deformation for dynamic visual effects.
    /// </summary>
    [Plugin("procedural-geometry", "Procedural Geometry")]
    public class ProceduralGeometryPlugin : Plugin
    {
        private Dictionary<string, GeometryManipulator> manipulators;
        private List<DeformationEffect> activeEffects;

        protected override PluginMetadata CreateMetadata()
        {
            return new PluginMetadata
            {
                Id = "procedural-geometry",
                Name = "Procedural Geometry",
                Version = new Version(1, 0, 0),
                Author = "Engine Developer",
                Description = "Manipulate game object geometry procedurally for dynamic effects",
                MinEngineVersion = new Version(1, 0, 0),
                Tags = { "Graphics", "Effects", "Geometry", "Procedural" }
            };
        }

        public override void OnLoad(PluginContext context)
        {
            context.LogInfo("Procedural Geometry plugin loading...");
            manipulators = new Dictionary<string, GeometryManipulator>();
            activeEffects = new List<DeformationEffect>();
            context.RegisterService("ProceduralGeometry", this);
        }

        public override void OnInitialize(PluginContext context)
        {
            context.LogInfo("Procedural Geometry initialized");
        }

        public override void OnUpdate(PluginContext context, float deltaTime)
        {
            // Update all active deformation effects
            for (int i = activeEffects.Count - 1; i >= 0; i--)
            {
                var effect = activeEffects[i];
                effect.Time += deltaTime;

                if (effect.IsActive)
                {
                    ApplyEffect(effect);
                }
                else
                {
                    activeEffects.RemoveAt(i);
                }
            }
        }

        private void ApplyEffect(DeformationEffect effect)
        {
            if (!manipulators.TryGetValue(effect.TargetId, out var manipulator))
                return;

            switch (effect.Type)
            {
                case EffectType.Wave:
                    ApplyWave(manipulator, effect);
                    break;
                case EffectType.Twist:
                    ApplyTwist(manipulator, effect);
                    break;
                case EffectType.Bend:
                    ApplyBend(manipulator, effect);
                    break;
                case EffectType.Inflate:
                    ApplyInflate(manipulator, effect);
                    break;
                case EffectType.Noise:
                    ApplyNoise(manipulator, effect);
                    break;
                case EffectType.Ripple:
                    ApplyRipple(manipulator, effect);
                    break;
                case EffectType.Pulse:
                    ApplyPulse(manipulator, effect);
                    break;
                case EffectType.Explode:
                    ApplyExplode(manipulator, effect);
                    break;
            }

            manipulator.UpdateMesh();
        }

        private void ApplyWave(GeometryManipulator manipulator, DeformationEffect effect)
        {
            float frequency = effect.GetParameter("Frequency", 2f);
            float amplitude = effect.GetParameter("Amplitude", 0.5f);
            Vector3 direction = effect.GetParameter("Direction", Vector3.Up);

            for (int i = 0; i < manipulator.VertexCount; i++)
            {
                Vector3 original = manipulator.GetOriginalVertex(i);
                float offset = (float)Math.Sin(original.X * frequency + effect.Time * 3f) * amplitude;
                manipulator.SetVertex(i, original + direction * offset);
            }
        }

        private void ApplyTwist(GeometryManipulator manipulator, DeformationEffect effect)
        {
            float amount = effect.GetParameter("Amount", 1f);
            Vector3 axis = effect.GetParameter("Axis", Vector3.Up);

            for (int i = 0; i < manipulator.VertexCount; i++)
            {
                Vector3 original = manipulator.GetOriginalVertex(i);
                float height = Vector3.Dot(original, axis);
                float angle = height * amount + effect.Time * 2f;

                Vector3 perpendicular = Vector3.Cross(axis, Vector3.Forward);
                if (perpendicular.LengthSquared() < 0.001f)
                    perpendicular = Vector3.Cross(axis, Vector3.Right);

                perpendicular.Normalize();
                Vector3 binormal = Vector3.Cross(axis, perpendicular);

                float cos = (float)Math.Cos(angle);
                float sin = (float)Math.Sin(angle);

                Vector3 rotated = new Vector3(
                    original.X * cos - original.Z * sin,
                    original.Y,
                    original.X * sin + original.Z * cos
                );

                manipulator.SetVertex(i, rotated);
            }
        }

        private void ApplyBend(GeometryManipulator manipulator, DeformationEffect effect)
        {
            float amount = effect.GetParameter("Amount", 0.5f);
            Vector3 direction = effect.GetParameter("Direction", Vector3.Right);

            for (int i = 0; i < manipulator.VertexCount; i++)
            {
                Vector3 original = manipulator.GetOriginalVertex(i);
                float bendFactor = original.Y * amount;
                manipulator.SetVertex(i, original + direction * bendFactor);
            }
        }

        private void ApplyInflate(GeometryManipulator manipulator, DeformationEffect effect)
        {
            float amount = effect.GetParameter("Amount", 1f);
            Vector3 center = effect.GetParameter("Center", Vector3.Zero);

            for (int i = 0; i < manipulator.VertexCount; i++)
            {
                Vector3 original = manipulator.GetOriginalVertex(i);
                Vector3 direction = Vector3.Normalize(original - center);
                float scale = 1f + amount * (float)Math.Sin(effect.Time * 2f);
                manipulator.SetVertex(i, original + direction * scale * 0.1f);
            }
        }

        private void ApplyNoise(GeometryManipulator manipulator, DeformationEffect effect)
        {
            float scale = effect.GetParameter("Scale", 1f);
            float speed = effect.GetParameter("Speed", 1f);

            for (int i = 0; i < manipulator.VertexCount; i++)
            {
                Vector3 original = manipulator.GetOriginalVertex(i);
                float noise = PerlinNoise(original.X * scale, original.Z * scale, effect.Time * speed);
                manipulator.SetVertex(i, original + Vector3.Up * noise);
            }
        }

        private void ApplyRipple(GeometryManipulator manipulator, DeformationEffect effect)
        {
            float frequency = effect.GetParameter("Frequency", 5f);
            float amplitude = effect.GetParameter("Amplitude", 0.3f);
            Vector3 center = effect.GetParameter("Center", Vector3.Zero);

            for (int i = 0; i < manipulator.VertexCount; i++)
            {
                Vector3 original = manipulator.GetOriginalVertex(i);
                float distance = Vector3.Distance(new Vector3(original.X, 0, original.Z), 
                                                  new Vector3(center.X, 0, center.Z));
                float offset = (float)Math.Sin(distance * frequency - effect.Time * 4f) * amplitude;
                manipulator.SetVertex(i, original + Vector3.Up * offset);
            }
        }

        private void ApplyPulse(GeometryManipulator manipulator, DeformationEffect effect)
        {
            float frequency = effect.GetParameter("Frequency", 2f);
            float amount = effect.GetParameter("Amount", 0.2f);

            float scale = 1f + (float)Math.Sin(effect.Time * frequency) * amount;
            for (int i = 0; i < manipulator.VertexCount; i++)
            {
                Vector3 original = manipulator.GetOriginalVertex(i);
                manipulator.SetVertex(i, original * scale);
            }
        }

        private void ApplyExplode(GeometryManipulator manipulator, DeformationEffect effect)
        {
            float amount = effect.GetParameter("Amount", 1f);
            Vector3 center = effect.GetParameter("Center", Vector3.Zero);

            for (int i = 0; i < manipulator.VertexCount; i++)
            {
                Vector3 original = manipulator.GetOriginalVertex(i);
                Vector3 direction = Vector3.Normalize(original - center);
                float distance = effect.Time * amount;
                manipulator.SetVertex(i, original + direction * distance);
            }
        }

        private float PerlinNoise(float x, float y, float z)
        {
            // Simple pseudo-perlin noise
            float value = 0f;
            value += (float)Math.Sin(x * 1.1f + z * 0.3f) * 0.5f;
            value += (float)Math.Sin(y * 0.7f + x * 0.5f) * 0.3f;
            value += (float)Math.Sin(z * 1.3f + y * 0.9f) * 0.2f;
            return value;
        }

        public GeometryManipulator CreateManipulator(string id, VertexPositionNormalTexture[] vertices, int[] indices)
        {
            var manipulator = new GeometryManipulator(vertices, indices);
            manipulators[id] = manipulator;
            return manipulator;
        }

        public void AddEffect(string targetId, EffectType type, float duration = -1f)
        {
            var effect = new DeformationEffect
            {
                TargetId = targetId,
                Type = type,
                Duration = duration
            };
            activeEffects.Add(effect);
        }

        public DeformationEffect AddEffect(string targetId, EffectType type, Dictionary<string, object> parameters, float duration = -1f)
        {
            var effect = new DeformationEffect
            {
                TargetId = targetId,
                Type = type,
                Duration = duration,
                Parameters = parameters
            };
            activeEffects.Add(effect);
            return effect;
        }

        public void RemoveEffect(DeformationEffect effect)
        {
            activeEffects.Remove(effect);
        }

        public void RemoveAllEffects(string targetId)
        {
            activeEffects.RemoveAll(e => e.TargetId == targetId);
        }

        public GeometryManipulator GetManipulator(string id)
        {
            return manipulators.TryGetValue(id, out var manipulator) ? manipulator : null;
        }

        public override void OnUnload(PluginContext context)
        {
            manipulators.Clear();
            activeEffects.Clear();
            context.UnregisterService("ProceduralGeometry");
            context.LogInfo("Procedural Geometry unloaded");
        }
    }

    public enum EffectType
    {
        Wave,       // Sine wave deformation
        Twist,      // Twisting around axis
        Bend,       // Bending
        Inflate,    // Inflation/deflation
        Noise,      // Perlin noise displacement
        Ripple,     // Radial ripple effect
        Pulse,      // Pulsing scale
        Explode     // Explosion from center
    }

    public class DeformationEffect
    {
        public string TargetId { get; set; }
        public EffectType Type { get; set; }
        public float Time { get; set; }
        public float Duration { get; set; } = -1f; // -1 = infinite
        public bool IsActive => Duration < 0 || Time < Duration;
        public Dictionary<string, object> Parameters { get; set; } = new Dictionary<string, object>();
        
        public DeformationEffect()
        {
            Parameters = new Dictionary<string, object>();
        }

        public T GetParameter<T>(string key, T defaultValue)
        {
            if (Parameters.TryGetValue(key, out var value) && value is T typed)
                return typed;
            return defaultValue;
        }

        public void SetParameter(string key, object value)
        {
            Parameters[key] = value;
        }
    }

    public class GeometryManipulator
    {
        private VertexPositionNormalTexture[] originalVertices;
        private VertexPositionNormalTexture[] workingVertices;
        private int[] indices;

        public int VertexCount => workingVertices.Length;
        public VertexPositionNormalTexture[] Vertices => workingVertices;
        public int[] Indices => indices;

        public GeometryManipulator(VertexPositionNormalTexture[] vertices, int[] indices)
        {
            this.originalVertices = new VertexPositionNormalTexture[vertices.Length];
            this.workingVertices = new VertexPositionNormalTexture[vertices.Length];
            Array.Copy(vertices, this.originalVertices, vertices.Length);
            Array.Copy(vertices, this.workingVertices, vertices.Length);
            this.indices = indices;
        }

        public Vector3 GetOriginalVertex(int index)
        {
            return originalVertices[index].Position;
        }

        public void SetVertex(int index, Vector3 position)
        {
            workingVertices[index].Position = position;
        }

        public void ResetToOriginal()
        {
            Array.Copy(originalVertices, workingVertices, originalVertices.Length);
        }

        public void RecalculateNormals()
        {
            // Reset normals
            for (int i = 0; i < workingVertices.Length; i++)
            {
                workingVertices[i].Normal = Vector3.Zero;
            }

            // Calculate normals from triangles
            for (int i = 0; i < indices.Length; i += 3)
            {
                int i0 = indices[i];
                int i1 = indices[i + 1];
                int i2 = indices[i + 2];

                Vector3 v0 = workingVertices[i0].Position;
                Vector3 v1 = workingVertices[i1].Position;
                Vector3 v2 = workingVertices[i2].Position;

                Vector3 edge1 = v1 - v0;
                Vector3 edge2 = v2 - v0;
                Vector3 normal = Vector3.Cross(edge1, edge2);

                workingVertices[i0].Normal += normal;
                workingVertices[i1].Normal += normal;
                workingVertices[i2].Normal += normal;
            }

            // Normalize
            for (int i = 0; i < workingVertices.Length; i++)
            {
                if (workingVertices[i].Normal.LengthSquared() > 0)
                {
                    workingVertices[i].Normal = Vector3.Normalize(workingVertices[i].Normal);
                }
            }
        }

        public void UpdateMesh()
        {
            RecalculateNormals();
        }

        public void ApplyTransform(Matrix transform)
        {
            for (int i = 0; i < workingVertices.Length; i++)
            {
                workingVertices[i].Position = Vector3.Transform(originalVertices[i].Position, transform);
            }
            RecalculateNormals();
        }

        public void ScaleUniform(float scale)
        {
            for (int i = 0; i < workingVertices.Length; i++)
            {
                workingVertices[i].Position = originalVertices[i].Position * scale;
            }
        }

        public void ScaleNonUniform(Vector3 scale)
        {
            for (int i = 0; i < workingVertices.Length; i++)
            {
                workingVertices[i].Position = originalVertices[i].Position * scale;
            }
        }
    }
}
