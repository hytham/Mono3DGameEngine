using Microsoft.Xna.Framework;
using System;

namespace Mono3DGameEngine.Particles
{
    /// <summary>
    /// Base class for particle modifiers that affect particle behavior.
    /// </summary>
    public abstract class ParticleModifier
    {
        public bool IsEnabled { get; set; } = true;

        public abstract void Apply(Particle particle, float deltaTime);
    }

    /// <summary>
    /// Applies wind force to particles.
    /// </summary>
    public class WindModifier : ParticleModifier
    {
        public Vector3 WindDirection { get; set; }
        public float WindStrength { get; set; }
        public float Turbulence { get; set; }
        private Random random = new Random();

        public WindModifier(Vector3 direction, float strength, float turbulence = 0.1f)
        {
            WindDirection = Vector3.Normalize(direction);
            WindStrength = strength;
            Turbulence = turbulence;
        }

        public override void Apply(Particle particle, float deltaTime)
        {
            if (!IsEnabled) return;

            // Base wind force
            Vector3 windForce = WindDirection * WindStrength;

            // Add turbulence
            if (Turbulence > 0)
            {
                windForce += new Vector3(
                    ((float)random.NextDouble() - 0.5f) * Turbulence,
                    ((float)random.NextDouble() - 0.5f) * Turbulence,
                    ((float)random.NextDouble() - 0.5f) * Turbulence
                );
            }

            particle.Acceleration += windForce;
        }
    }

    /// <summary>
    /// Applies drag/air resistance to particles.
    /// </summary>
    public class DragModifier : ParticleModifier
    {
        public float DragCoefficient { get; set; }

        public DragModifier(float dragCoefficient = 0.1f)
        {
            DragCoefficient = dragCoefficient;
        }

        public override void Apply(Particle particle, float deltaTime)
        {
            if (!IsEnabled) return;

            // Apply drag force opposite to velocity
            particle.Velocity *= (1.0f - DragCoefficient * deltaTime);
        }
    }

    /// <summary>
    /// Attracts or repels particles from a point.
    /// </summary>
    public class AttractorModifier : ParticleModifier
    {
        public Vector3 Position { get; set; }
        public float Strength { get; set; }
        public float MaxDistance { get; set; }

        public AttractorModifier(Vector3 position, float strength, float maxDistance = float.MaxValue)
        {
            Position = position;
            Strength = strength;
            MaxDistance = maxDistance;
        }

        public override void Apply(Particle particle, float deltaTime)
        {
            if (!IsEnabled) return;

            Vector3 direction = Position - particle.Position;
            float distance = direction.Length();

            if (distance > MaxDistance || distance < 0.01f)
                return;

            direction.Normalize();

            // Force falls off with distance squared (inverse square law)
            float forceMagnitude = Strength / (distance * distance);
            particle.Acceleration += direction * forceMagnitude;
        }
    }

    /// <summary>
    /// Applies vortex/tornado effect to particles.
    /// </summary>
    public class VortexModifier : ParticleModifier
    {
        public Vector3 Position { get; set; }
        public Vector3 Axis { get; set; }
        public float Strength { get; set; }
        public float InwardPull { get; set; }

        public VortexModifier(Vector3 position, Vector3 axis, float strength, float inwardPull = 0.5f)
        {
            Position = position;
            Axis = Vector3.Normalize(axis);
            Strength = strength;
            InwardPull = inwardPull;
        }

        public override void Apply(Particle particle, float deltaTime)
        {
            if (!IsEnabled) return;

            Vector3 toParticle = particle.Position - Position;
            
            // Project onto the plane perpendicular to axis
            float distanceAlongAxis = Vector3.Dot(toParticle, Axis);
            Vector3 pointOnAxis = Position + Axis * distanceAlongAxis;
            Vector3 radialVector = particle.Position - pointOnAxis;
            
            float radialDistance = radialVector.Length();
            if (radialDistance < 0.01f)
                return;

            Vector3 radialDirection = radialVector / radialDistance;

            // Tangential force (spinning)
            Vector3 tangent = Vector3.Cross(Axis, radialDirection);
            particle.Acceleration += tangent * Strength;

            // Inward pull
            particle.Acceleration -= radialDirection * InwardPull;
        }
    }

    /// <summary>
    /// Keeps particles within a spherical boundary.
    /// </summary>
    public class SphericalBoundaryModifier : ParticleModifier
    {
        public Vector3 Center { get; set; }
        public float Radius { get; set; }
        public float Bounciness { get; set; }

        public SphericalBoundaryModifier(Vector3 center, float radius, float bounciness = 0.5f)
        {
            Center = center;
            Radius = radius;
            Bounciness = bounciness;
        }

        public override void Apply(Particle particle, float deltaTime)
        {
            if (!IsEnabled) return;

            Vector3 toParticle = particle.Position - Center;
            float distance = toParticle.Length();

            if (distance > Radius)
            {
                // Push particle back inside
                Vector3 normal = toParticle / distance;
                particle.Position = Center + normal * Radius;

                // Reflect velocity
                particle.Velocity = Vector3.Reflect(particle.Velocity, -normal) * Bounciness;
            }
        }
    }

    /// <summary>
    /// Keeps particles within a box boundary.
    /// </summary>
    public class BoxBoundaryModifier : ParticleModifier
    {
        public BoundingBox Bounds { get; set; }
        public float Bounciness { get; set; }

        public BoxBoundaryModifier(BoundingBox bounds, float bounciness = 0.5f)
        {
            Bounds = bounds;
            Bounciness = bounciness;
        }

        public override void Apply(Particle particle, float deltaTime)
        {
            if (!IsEnabled) return;

            Vector3 pos = particle.Position;
            Vector3 vel = particle.Velocity;

            // Check each axis
            if (pos.X < Bounds.Min.X)
            {
                pos.X = Bounds.Min.X;
                vel.X = Math.Abs(vel.X) * Bounciness;
            }
            else if (pos.X > Bounds.Max.X)
            {
                pos.X = Bounds.Max.X;
                vel.X = -Math.Abs(vel.X) * Bounciness;
            }

            if (pos.Y < Bounds.Min.Y)
            {
                pos.Y = Bounds.Min.Y;
                vel.Y = Math.Abs(vel.Y) * Bounciness;
            }
            else if (pos.Y > Bounds.Max.Y)
            {
                pos.Y = Bounds.Max.Y;
                vel.Y = -Math.Abs(vel.Y) * Bounciness;
            }

            if (pos.Z < Bounds.Min.Z)
            {
                pos.Z = Bounds.Min.Z;
                vel.Z = Math.Abs(vel.Z) * Bounciness;
            }
            else if (pos.Z > Bounds.Max.Z)
            {
                pos.Z = Bounds.Max.Z;
                vel.Z = -Math.Abs(vel.Z) * Bounciness;
            }

            particle.Position = pos;
            particle.Velocity = vel;
        }
    }

    /// <summary>
    /// Applies turbulence/noise to particle movement.
    /// </summary>
    public class TurbulenceModifier : ParticleModifier
    {
        public float Strength { get; set; }
        public float Frequency { get; set; }
        private Random random = new Random();

        public TurbulenceModifier(float strength, float frequency = 1.0f)
        {
            Strength = strength;
            Frequency = frequency;
        }

        public override void Apply(Particle particle, float deltaTime)
        {
            if (!IsEnabled) return;

            Vector3 turbulence = new Vector3(
                ((float)random.NextDouble() - 0.5f) * 2f,
                ((float)random.NextDouble() - 0.5f) * 2f,
                ((float)random.NextDouble() - 0.5f) * 2f
            );

            particle.Acceleration += turbulence * Strength * Frequency;
        }
    }

    /// <summary>
    /// Colors particles based on their velocity.
    /// </summary>
    public class VelocityColorModifier : ParticleModifier
    {
        public Color SlowColor { get; set; }
        public Color FastColor { get; set; }
        public float MinSpeed { get; set; }
        public float MaxSpeed { get; set; }

        public VelocityColorModifier(Color slowColor, Color fastColor, float minSpeed = 0f, float maxSpeed = 10f)
        {
            SlowColor = slowColor;
            FastColor = fastColor;
            MinSpeed = minSpeed;
            MaxSpeed = maxSpeed;
        }

        public override void Apply(Particle particle, float deltaTime)
        {
            if (!IsEnabled) return;

            float speed = particle.Velocity.Length();
            float t = MathHelper.Clamp((speed - MinSpeed) / (MaxSpeed - MinSpeed), 0f, 1f);
            particle.Color = Color.Lerp(SlowColor, FastColor, t);
        }
    }

    /// <summary>
    /// Kills particles that leave a specified boundary.
    /// </summary>
    public class KillBoundaryModifier : ParticleModifier
    {
        public BoundingBox Bounds { get; set; }

        public KillBoundaryModifier(BoundingBox bounds)
        {
            Bounds = bounds;
        }

        public override void Apply(Particle particle, float deltaTime)
        {
            if (!IsEnabled) return;

            if (!Bounds.Contains(particle.Position).Equals(ContainmentType.Contains))
            {
                particle.TimeRemaining = 0; // Kill the particle
            }
        }
    }

    /// <summary>
    /// Applies orbital motion around a point.
    /// </summary>
    public class OrbitalModifier : ParticleModifier
    {
        public Vector3 Center { get; set; }
        public float OrbitSpeed { get; set; }
        public Vector3 OrbitAxis { get; set; }

        public OrbitalModifier(Vector3 center, float orbitSpeed, Vector3? orbitAxis = null)
        {
            Center = center;
            OrbitSpeed = orbitSpeed;
            OrbitAxis = Vector3.Normalize(orbitAxis ?? Vector3.Up);
        }

        public override void Apply(Particle particle, float deltaTime)
        {
            if (!IsEnabled) return;

            Vector3 toParticle = particle.Position - Center;
            float distance = toParticle.Length();
            
            if (distance < 0.01f)
                return;

            // Calculate tangent for orbital motion
            Vector3 radialDirection = toParticle / distance;
            Vector3 tangent = Vector3.Cross(OrbitAxis, radialDirection);
            
            // Apply orbital velocity
            particle.Velocity += tangent * OrbitSpeed * deltaTime;
        }
    }
}
