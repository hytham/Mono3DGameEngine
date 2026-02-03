using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;

namespace Mono3DGameEngine.Particles
{
    /// <summary>
    /// Represents a single particle with position, velocity, color, and lifetime.
    /// </summary>
    public class Particle
    {
        /// <summary>
        /// Current position of the particle in world space.
        /// </summary>
        public Vector3 Position { get; set; }

        /// <summary>
        /// Current velocity of the particle.
        /// </summary>
        public Vector3 Velocity { get; set; }

        /// <summary>
        /// Current acceleration affecting the particle.
        /// </summary>
        public Vector3 Acceleration { get; set; }

        /// <summary>
        /// Current color of the particle.
        /// </summary>
        public Color Color { get; set; }

        /// <summary>
        /// Initial color when the particle was spawned.
        /// </summary>
        public Color StartColor { get; set; }

        /// <summary>
        /// Target color to lerp towards over lifetime.
        /// </summary>
        public Color EndColor { get; set; }

        /// <summary>
        /// Current size/scale of the particle.
        /// </summary>
        public float Size { get; set; }

        /// <summary>
        /// Initial size when the particle was spawned.
        /// </summary>
        public float StartSize { get; set; }

        /// <summary>
        /// Target size to lerp towards over lifetime.
        /// </summary>
        public float EndSize { get; set; }

        /// <summary>
        /// Current rotation angle in radians.
        /// </summary>
        public float Rotation { get; set; }

        /// <summary>
        /// Rotation speed in radians per second.
        /// </summary>
        public float RotationSpeed { get; set; }

        /// <summary>
        /// Total lifetime of the particle in seconds.
        /// </summary>
        public float Lifetime { get; set; }

        /// <summary>
        /// Time remaining before the particle dies.
        /// </summary>
        public float TimeRemaining { get; set; }

        /// <summary>
        /// Normalized age of the particle (0 = just spawned, 1 = about to die).
        /// </summary>
        public float NormalizedAge => 1.0f - (TimeRemaining / Lifetime);

        /// <summary>
        /// Whether this particle is still alive.
        /// </summary>
        public bool IsAlive => TimeRemaining > 0;

        /// <summary>
        /// Custom data that can be used by particle modifiers.
        /// </summary>
        public object UserData { get; set; }

        public Particle()
        {
            Position = Vector3.Zero;
            Velocity = Vector3.Zero;
            Acceleration = Vector3.Zero;
            Color = Color.White;
            StartColor = Color.White;
            EndColor = Color.White;
            Size = 1.0f;
            StartSize = 1.0f;
            EndSize = 1.0f;
            Rotation = 0f;
            RotationSpeed = 0f;
            Lifetime = 1.0f;
            TimeRemaining = 1.0f;
        }

        /// <summary>
        /// Initializes the particle with the given parameters.
        /// </summary>
        public void Initialize(Vector3 position, Vector3 velocity, Color startColor, Color endColor,
            float startSize, float endSize, float lifetime, float rotation = 0f, float rotationSpeed = 0f)
        {
            Position = position;
            Velocity = velocity;
            Acceleration = Vector3.Zero;
            StartColor = startColor;
            EndColor = endColor;
            Color = startColor;
            StartSize = startSize;
            EndSize = endSize;
            Size = startSize;
            Rotation = rotation;
            RotationSpeed = rotationSpeed;
            Lifetime = lifetime;
            TimeRemaining = lifetime;
        }

        /// <summary>
        /// Updates the particle state.
        /// </summary>
        public void Update(float deltaTime)
        {
            if (!IsAlive)
                return;

            // Update lifetime
            TimeRemaining -= deltaTime;

            if (!IsAlive)
                return;

            // Update physics
            Velocity += Acceleration * deltaTime;
            Position += Velocity * deltaTime;

            // Update rotation
            Rotation += RotationSpeed * deltaTime;

            // Interpolate color based on age
            float age = NormalizedAge;
            Color = Color.Lerp(StartColor, EndColor, age);

            // Interpolate size based on age
            Size = MathHelper.Lerp(StartSize, EndSize, age);
        }

        /// <summary>
        /// Resets the particle to an inactive state.
        /// </summary>
        public void Reset()
        {
            TimeRemaining = 0;
            Position = Vector3.Zero;
            Velocity = Vector3.Zero;
            Acceleration = Vector3.Zero;
            UserData = null;
        }
    }
}
