using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;

namespace Mono3DGameEngine.Particles
{
    /// <summary>
    /// Configuration for particle emission.
    /// </summary>
    public class ParticleEmitterSettings
    {
        public Vector3 Position { get; set; } = Vector3.Zero;
        public float EmissionRate { get; set; } = 10f; // particles per second
        public int MaxParticles { get; set; } = 1000;
        public bool Looping { get; set; } = true;
        public float Duration { get; set; } = -1f; // -1 = infinite

        // Particle spawn properties
        public Vector3 MinVelocity { get; set; } = new Vector3(-1, 1, -1);
        public Vector3 MaxVelocity { get; set; } = new Vector3(1, 3, 1);
        public float MinLifetime { get; set; } = 1.0f;
        public float MaxLifetime { get; set; } = 2.0f;
        public float MinSize { get; set; } = 1.0f;
        public float MaxSize { get; set; } = 2.0f;
        public float MinEndSize { get; set; } = 0.1f;
        public float MaxEndSize { get; set; } = 0.5f;
        
        public Color MinStartColor { get; set; } = Color.White;
        public Color MaxStartColor { get; set; } = Color.White;
        public Color MinEndColor { get; set; } = new Color(255, 255, 255, 0);
        public Color MaxEndColor { get; set; } = new Color(255, 255, 255, 0);

        public float MinRotationSpeed { get; set; } = -1f;
        public float MaxRotationSpeed { get; set; } = 1f;

        // Emission shape
        public EmissionShape Shape { get; set; } = EmissionShape.Point;
        public float ShapeRadius { get; set; } = 1.0f;
        public Vector3 ShapeSize { get; set; } = Vector3.One;

        // Gravity and forces
        public Vector3 Gravity { get; set; } = new Vector3(0, -9.8f, 0);
    }

    /// <summary>
    /// Defines the shape from which particles are emitted.
    /// </summary>
    public enum EmissionShape
    {
        Point,
        Sphere,
        Hemisphere,
        Box,
        Circle,
        Cone
    }

    /// <summary>
    /// Emits and manages particles based on settings.
    /// </summary>
    public class ParticleEmitter
    {
        private ParticleEmitterSettings settings;
        private List<Particle> particles;
        private Random random;
        private float emissionTimer;
        private float durationTimer;
        private bool isActive;

        public ParticleEmitterSettings Settings
        {
            get => settings;
            set => settings = value;
        }

        public IReadOnlyList<Particle> Particles => particles;

        public Vector3 Position
        {
            get => settings.Position;
            set => settings.Position = value;
        }

        public bool IsActive
        {
            get => isActive;
            set => isActive = value;
        }

        public int ActiveParticleCount
        {
            get
            {
                int count = 0;
                foreach (var particle in particles)
                {
                    if (particle.IsAlive) count++;
                }
                return count;
            }
        }

        public ParticleEmitter(ParticleEmitterSettings settings = null)
        {
            this.settings = settings ?? new ParticleEmitterSettings();
            this.particles = new List<Particle>();
            this.random = new Random();
            this.emissionTimer = 0f;
            this.durationTimer = 0f;
            this.isActive = true;

            // Pre-allocate particles
            for (int i = 0; i < this.settings.MaxParticles; i++)
            {
                particles.Add(new Particle());
            }
        }

        public void Play()
        {
            isActive = true;
            durationTimer = 0f;
        }

        public void Stop()
        {
            isActive = false;
        }

        public void Clear()
        {
            foreach (var particle in particles)
            {
                particle.Reset();
            }
        }

        public void Update(float deltaTime)
        {
            // Update duration
            if (settings.Duration > 0)
            {
                durationTimer += deltaTime;
                if (durationTimer >= settings.Duration)
                {
                    if (settings.Looping)
                    {
                        durationTimer = 0f;
                    }
                    else
                    {
                        isActive = false;
                    }
                }
            }

            // Emit new particles
            if (isActive)
            {
                emissionTimer += deltaTime;
                float emissionInterval = 1.0f / settings.EmissionRate;

                while (emissionTimer >= emissionInterval)
                {
                    EmitParticle();
                    emissionTimer -= emissionInterval;
                }
            }

            // Update existing particles
            foreach (var particle in particles)
            {
                if (particle.IsAlive)
                {
                    // Apply gravity
                    particle.Acceleration = settings.Gravity;
                    particle.Update(deltaTime);
                }
            }
        }

        private void EmitParticle()
        {
            // Find an inactive particle
            Particle particle = null;
            foreach (var p in particles)
            {
                if (!p.IsAlive)
                {
                    particle = p;
                    break;
                }
            }

            if (particle == null)
                return; // No available particles

            // Generate particle properties
            Vector3 position = settings.Position + GetEmissionOffset();
            Vector3 velocity = GetRandomVector3(settings.MinVelocity, settings.MaxVelocity);
            Color startColor = GetRandomColor(settings.MinStartColor, settings.MaxStartColor);
            Color endColor = GetRandomColor(settings.MinEndColor, settings.MaxEndColor);
            float lifetime = GetRandomFloat(settings.MinLifetime, settings.MaxLifetime);
            float startSize = GetRandomFloat(settings.MinSize, settings.MaxSize);
            float endSize = GetRandomFloat(settings.MinEndSize, settings.MaxEndSize);
            float rotation = GetRandomFloat(0, MathHelper.TwoPi);
            float rotationSpeed = GetRandomFloat(settings.MinRotationSpeed, settings.MaxRotationSpeed);

            particle.Initialize(position, velocity, startColor, endColor, startSize, endSize, 
                lifetime, rotation, rotationSpeed);
        }

        private Vector3 GetEmissionOffset()
        {
            switch (settings.Shape)
            {
                case EmissionShape.Point:
                    return Vector3.Zero;

                case EmissionShape.Sphere:
                    return GetRandomPointInSphere(settings.ShapeRadius);

                case EmissionShape.Hemisphere:
                    Vector3 point = GetRandomPointInSphere(settings.ShapeRadius);
                    point.Y = Math.Abs(point.Y);
                    return point;

                case EmissionShape.Box:
                    return new Vector3(
                        GetRandomFloat(-settings.ShapeSize.X, settings.ShapeSize.X) * 0.5f,
                        GetRandomFloat(-settings.ShapeSize.Y, settings.ShapeSize.Y) * 0.5f,
                        GetRandomFloat(-settings.ShapeSize.Z, settings.ShapeSize.Z) * 0.5f
                    );

                case EmissionShape.Circle:
                    float angle = GetRandomFloat(0, MathHelper.TwoPi);
                    float distance = GetRandomFloat(0, settings.ShapeRadius);
                    return new Vector3(
                        (float)Math.Cos(angle) * distance,
                        0,
                        (float)Math.Sin(angle) * distance
                    );

                case EmissionShape.Cone:
                    float coneAngle = GetRandomFloat(0, MathHelper.TwoPi);
                    float coneDistance = GetRandomFloat(0, settings.ShapeRadius);
                    float coneHeight = GetRandomFloat(0, settings.ShapeSize.Y);
                    return new Vector3(
                        (float)Math.Cos(coneAngle) * coneDistance * (coneHeight / settings.ShapeSize.Y),
                        coneHeight,
                        (float)Math.Sin(coneAngle) * coneDistance * (coneHeight / settings.ShapeSize.Y)
                    );

                default:
                    return Vector3.Zero;
            }
        }

        private Vector3 GetRandomPointInSphere(float radius)
        {
            float u = (float)random.NextDouble();
            float v = (float)random.NextDouble();
            float theta = MathHelper.TwoPi * u;
            float phi = (float)Math.Acos(2.0 * v - 1.0);
            float r = radius * (float)Math.Pow(random.NextDouble(), 1.0 / 3.0);

            float sinTheta = (float)Math.Sin(theta);
            float cosTheta = (float)Math.Cos(theta);
            float sinPhi = (float)Math.Sin(phi);
            float cosPhi = (float)Math.Cos(phi);

            return new Vector3(
                r * sinPhi * cosTheta,
                r * sinPhi * sinTheta,
                r * cosPhi
            );
        }

        private float GetRandomFloat(float min, float max)
        {
            return MathHelper.Lerp(min, max, (float)random.NextDouble());
        }

        private Vector3 GetRandomVector3(Vector3 min, Vector3 max)
        {
            return new Vector3(
                GetRandomFloat(min.X, max.X),
                GetRandomFloat(min.Y, max.Y),
                GetRandomFloat(min.Z, max.Z)
            );
        }

        private Color GetRandomColor(Color min, Color max)
        {
            return new Color(
                (int)GetRandomFloat(min.R, max.R),
                (int)GetRandomFloat(min.G, max.G),
                (int)GetRandomFloat(min.B, max.B),
                (int)GetRandomFloat(min.A, max.A)
            );
        }
    }
}
