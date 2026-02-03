using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;

namespace Mono3DGameEngine.Particles
{
    /// <summary>
    /// Manages particle rendering and multiple emitters.
    /// </summary>
    public class ParticleSystem : IDisposable
    {
        private GraphicsDevice graphicsDevice;
        private Effect effect;
        private Texture2D particleTexture;
        private List<ParticleEmitter> emitters;
        private BlendState blendState;
        private DepthStencilState depthStencilState;
        private List<ParticleModifier> modifiers;

        // Vertex data for billboard rendering
        private VertexBuffer vertexBuffer;
        private IndexBuffer indexBuffer;
        private DynamicVertexBuffer instanceBuffer;
        private VertexBufferBinding[] bindings;

        public BlendState BlendState
        {
            get => blendState;
            set => blendState = value;
        }

        public DepthStencilState DepthStencilState
        {
            get => depthStencilState;
            set => depthStencilState = value;
        }

        public Texture2D ParticleTexture
        {
            get => particleTexture;
            set => particleTexture = value;
        }

        public Effect Effect
        {
            get => effect;
            set => effect = value;
        }

        public IReadOnlyList<ParticleEmitter> Emitters => emitters;

        public ParticleSystem(GraphicsDevice graphicsDevice, Effect effect = null, Texture2D particleTexture = null)
        {
            this.graphicsDevice = graphicsDevice ?? throw new ArgumentNullException(nameof(graphicsDevice));
            this.effect = effect;
            this.particleTexture = particleTexture ?? CreateDefaultParticleTexture();
            this.emitters = new List<ParticleEmitter>();
            this.modifiers = new List<ParticleModifier>();

            // Default blend state for additive blending
            this.blendState = BlendState.Additive;
            this.depthStencilState = DepthStencilState.DepthRead;

            InitializeBuffers();
        }

        private void InitializeBuffers()
        {
            // Create a quad for billboarding
            VertexPositionTexture[] vertices = new VertexPositionTexture[]
            {
                new VertexPositionTexture(new Vector3(-0.5f, -0.5f, 0), new Vector2(0, 1)),
                new VertexPositionTexture(new Vector3(-0.5f, 0.5f, 0), new Vector2(0, 0)),
                new VertexPositionTexture(new Vector3(0.5f, 0.5f, 0), new Vector2(1, 0)),
                new VertexPositionTexture(new Vector3(0.5f, -0.5f, 0), new Vector2(1, 1))
            };

            short[] indices = new short[] { 0, 1, 2, 0, 2, 3 };

            vertexBuffer = new VertexBuffer(graphicsDevice, typeof(VertexPositionTexture), 4, BufferUsage.WriteOnly);
            vertexBuffer.SetData(vertices);

            indexBuffer = new IndexBuffer(graphicsDevice, IndexElementSize.SixteenBits, 6, BufferUsage.WriteOnly);
            indexBuffer.SetData(indices);
        }

        private Texture2D CreateDefaultParticleTexture()
        {
            // Create a simple circular gradient texture
            int size = 64;
            Texture2D texture = new Texture2D(graphicsDevice, size, size);
            Color[] data = new Color[size * size];

            Vector2 center = new Vector2(size / 2f, size / 2f);
            float maxDistance = size / 2f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 pos = new Vector2(x, y);
                    float distance = Vector2.Distance(pos, center);
                    float alpha = 1.0f - MathHelper.Clamp(distance / maxDistance, 0, 1);
                    alpha = (float)Math.Pow(alpha, 2); // Smooth falloff
                    data[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            texture.SetData(data);
            return texture;
        }

        public ParticleEmitter AddEmitter(ParticleEmitterSettings settings = null)
        {
            var emitter = new ParticleEmitter(settings);
            emitters.Add(emitter);
            return emitter;
        }

        public void RemoveEmitter(ParticleEmitter emitter)
        {
            emitters.Remove(emitter);
        }

        public void AddModifier(ParticleModifier modifier)
        {
            modifiers.Add(modifier);
        }

        public void RemoveModifier(ParticleModifier modifier)
        {
            modifiers.Remove(modifier);
        }

        public void Update(float deltaTime)
        {
            // Update all emitters
            foreach (var emitter in emitters)
            {
                emitter.Update(deltaTime);

                // Apply modifiers to particles
                foreach (var modifier in modifiers)
                {
                    foreach (var particle in emitter.Particles)
                    {
                        if (particle.IsAlive)
                        {
                            modifier.Apply(particle, deltaTime);
                        }
                    }
                }
            }
        }

        public void Draw(Matrix view, Matrix projection)
        {
            if (emitters.Count == 0)
                return;

            // Save current render states
            var oldBlendState = graphicsDevice.BlendState;
            var oldDepthStencilState = graphicsDevice.DepthStencilState;

            // Set particle render states
            graphicsDevice.BlendState = blendState;
            graphicsDevice.DepthStencilState = depthStencilState;

            // Draw particles
            if (effect is BasicEffect basicEffect)
            {
                DrawWithBasicEffect(basicEffect, view, projection);
            }
            else if (effect != null)
            {
                DrawWithCustomEffect(effect, view, projection);
            }
            else
            {
                // Create a temporary basic effect
                using (var tempEffect = new BasicEffect(graphicsDevice))
                {
                    DrawWithBasicEffect(tempEffect, view, projection);
                }
            }

            // Restore render states
            graphicsDevice.BlendState = oldBlendState;
            graphicsDevice.DepthStencilState = oldDepthStencilState;
        }

        private void DrawWithBasicEffect(BasicEffect basicEffect, Matrix view, Matrix projection)
        {
            basicEffect.View = view;
            basicEffect.Projection = projection;
            basicEffect.TextureEnabled = true;
            basicEffect.Texture = particleTexture;
            basicEffect.VertexColorEnabled = true;

            graphicsDevice.SetVertexBuffer(vertexBuffer);
            graphicsDevice.Indices = indexBuffer;

            // Extract camera position and axes for billboarding
            Matrix invView = Matrix.Invert(view);
            Vector3 cameraPos = invView.Translation;
            Vector3 cameraRight = invView.Right;
            Vector3 cameraUp = invView.Up;

            foreach (var emitter in emitters)
            {
                foreach (var particle in emitter.Particles)
                {
                    if (!particle.IsAlive)
                        continue;

                    // Create billboard matrix
                    Matrix billboard = CreateBillboardMatrix(particle, cameraRight, cameraUp);
                    basicEffect.World = billboard;
                    basicEffect.DiffuseColor = particle.Color.ToVector3();
                    basicEffect.Alpha = particle.Color.A / 255f;

                    foreach (EffectPass pass in basicEffect.CurrentTechnique.Passes)
                    {
                        pass.Apply();
                        graphicsDevice.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, 2);
                    }
                }
            }
        }

        private void DrawWithCustomEffect(Effect customEffect, Matrix view, Matrix projection)
        {
            // Set common parameters if they exist
            customEffect.Parameters["View"]?.SetValue(view);
            customEffect.Parameters["Projection"]?.SetValue(projection);
            customEffect.Parameters["Texture"]?.SetValue(particleTexture);

            graphicsDevice.SetVertexBuffer(vertexBuffer);
            graphicsDevice.Indices = indexBuffer;

            Matrix invView = Matrix.Invert(view);
            Vector3 cameraRight = invView.Right;
            Vector3 cameraUp = invView.Up;

            foreach (var emitter in emitters)
            {
                foreach (var particle in emitter.Particles)
                {
                    if (!particle.IsAlive)
                        continue;

                    Matrix billboard = CreateBillboardMatrix(particle, cameraRight, cameraUp);
                    customEffect.Parameters["World"]?.SetValue(billboard);
                    customEffect.Parameters["ParticleColor"]?.SetValue(particle.Color.ToVector4());

                    foreach (EffectPass pass in customEffect.CurrentTechnique.Passes)
                    {
                        pass.Apply();
                        graphicsDevice.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, 2);
                    }
                }
            }
        }

        private Matrix CreateBillboardMatrix(Particle particle, Vector3 cameraRight, Vector3 cameraUp)
        {
            // Create rotation matrix
            Matrix rotation = Matrix.CreateRotationZ(particle.Rotation);

            // Create scale matrix
            Matrix scale = Matrix.CreateScale(particle.Size);

            // Create billboard orientation
            Vector3 forward = Vector3.Cross(cameraRight, cameraUp);
            Matrix billboard = new Matrix(
                cameraRight.X, cameraRight.Y, cameraRight.Z, 0,
                cameraUp.X, cameraUp.Y, cameraUp.Z, 0,
                forward.X, forward.Y, forward.Z, 0,
                0, 0, 0, 1
            );

            // Combine transformations
            return scale * rotation * billboard * Matrix.CreateTranslation(particle.Position);
        }

        public void Dispose()
        {
            vertexBuffer?.Dispose();
            indexBuffer?.Dispose();
            instanceBuffer?.Dispose();
            
            if (particleTexture != null && !particleTexture.IsDisposed)
            {
                particleTexture.Dispose();
            }
        }
    }
}
