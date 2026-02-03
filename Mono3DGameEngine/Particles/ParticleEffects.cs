using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Mono3DGameEngine.Particles
{
    /// <summary>
    /// Pre-configured particle effects for common use cases.
    /// </summary>
    public static class ParticleEffects
    {
        /// <summary>
        /// Creates a fire effect.
        /// </summary>
        public static ParticleEmitterSettings CreateFire()
        {
            return new ParticleEmitterSettings
            {
                EmissionRate = 50f,
                MaxParticles = 200,
                Looping = true,
                
                MinVelocity = new Vector3(-0.5f, 2f, -0.5f),
                MaxVelocity = new Vector3(0.5f, 4f, 0.5f),
                
                MinLifetime = 0.5f,
                MaxLifetime = 1.5f,
                
                MinSize = 0.5f,
                MaxSize = 1.5f,
                MinEndSize = 0.1f,
                MaxEndSize = 0.3f,
                
                MinStartColor = new Color(255, 100, 0, 255),
                MaxStartColor = new Color(255, 200, 50, 255),
                MinEndColor = new Color(255, 0, 0, 0),
                MaxEndColor = new Color(100, 0, 0, 0),
                
                MinRotationSpeed = -1f,
                MaxRotationSpeed = 1f,
                
                Shape = EmissionShape.Circle,
                ShapeRadius = 0.5f,
                
                Gravity = new Vector3(0, 1f, 0) // Fire rises
            };
        }

        /// <summary>
        /// Creates a smoke effect.
        /// </summary>
        public static ParticleEmitterSettings CreateSmoke()
        {
            return new ParticleEmitterSettings
            {
                EmissionRate = 20f,
                MaxParticles = 100,
                Looping = true,
                
                MinVelocity = new Vector3(-0.2f, 1f, -0.2f),
                MaxVelocity = new Vector3(0.2f, 2f, 0.2f),
                
                MinLifetime = 2f,
                MaxLifetime = 4f,
                
                MinSize = 1f,
                MaxSize = 2f,
                MinEndSize = 3f,
                MaxEndSize = 5f,
                
                MinStartColor = new Color(100, 100, 100, 150),
                MaxStartColor = new Color(150, 150, 150, 200),
                MinEndColor = new Color(80, 80, 80, 0),
                MaxEndColor = new Color(120, 120, 120, 0),
                
                MinRotationSpeed = -0.5f,
                MaxRotationSpeed = 0.5f,
                
                Shape = EmissionShape.Circle,
                ShapeRadius = 0.3f,
                
                Gravity = new Vector3(0, 0.5f, 0) // Smoke rises slowly
            };
        }

        /// <summary>
        /// Creates an explosion effect.
        /// </summary>
        public static ParticleEmitterSettings CreateExplosion()
        {
            return new ParticleEmitterSettings
            {
                EmissionRate = 1000f,
                MaxParticles = 500,
                Looping = false,
                Duration = 0.1f, // Short burst
                
                MinVelocity = new Vector3(-10f, -10f, -10f),
                MaxVelocity = new Vector3(10f, 10f, 10f),
                
                MinLifetime = 0.5f,
                MaxLifetime = 2f,
                
                MinSize = 0.3f,
                MaxSize = 1f,
                MinEndSize = 0.1f,
                MaxEndSize = 0.2f,
                
                MinStartColor = new Color(255, 200, 100, 255),
                MaxStartColor = new Color(255, 255, 200, 255),
                MinEndColor = new Color(255, 100, 0, 0),
                MaxEndColor = new Color(200, 50, 0, 0),
                
                MinRotationSpeed = -5f,
                MaxRotationSpeed = 5f,
                
                Shape = EmissionShape.Sphere,
                ShapeRadius = 0.5f,
                
                Gravity = new Vector3(0, -9.8f, 0)
            };
        }

        /// <summary>
        /// Creates a sparkle/magic effect.
        /// </summary>
        public static ParticleEmitterSettings CreateSparkles()
        {
            return new ParticleEmitterSettings
            {
                EmissionRate = 30f,
                MaxParticles = 150,
                Looping = true,
                
                MinVelocity = new Vector3(-1f, -1f, -1f),
                MaxVelocity = new Vector3(1f, 1f, 1f),
                
                MinLifetime = 0.5f,
                MaxLifetime = 1.5f,
                
                MinSize = 0.2f,
                MaxSize = 0.5f,
                MinEndSize = 0.05f,
                MaxEndSize = 0.1f,
                
                MinStartColor = new Color(255, 255, 100, 255),
                MaxStartColor = new Color(255, 255, 255, 255),
                MinEndColor = new Color(255, 200, 100, 0),
                MaxEndColor = new Color(255, 255, 200, 0),
                
                MinRotationSpeed = -3f,
                MaxRotationSpeed = 3f,
                
                Shape = EmissionShape.Sphere,
                ShapeRadius = 1f,
                
                Gravity = Vector3.Zero
            };
        }

        /// <summary>
        /// Creates a rain effect.
        /// </summary>
        public static ParticleEmitterSettings CreateRain()
        {
            return new ParticleEmitterSettings
            {
                EmissionRate = 200f,
                MaxParticles = 1000,
                Looping = true,
                
                MinVelocity = new Vector3(-0.5f, -20f, -0.5f),
                MaxVelocity = new Vector3(0.5f, -15f, 0.5f),
                
                MinLifetime = 2f,
                MaxLifetime = 3f,
                
                MinSize = 0.1f,
                MaxSize = 0.2f,
                MinEndSize = 0.1f,
                MaxEndSize = 0.2f,
                
                MinStartColor = new Color(150, 150, 200, 200),
                MaxStartColor = new Color(180, 180, 220, 255),
                MinEndColor = new Color(150, 150, 200, 0),
                MaxEndColor = new Color(180, 180, 220, 100),
                
                MinRotationSpeed = 0f,
                MaxRotationSpeed = 0f,
                
                Shape = EmissionShape.Box,
                ShapeSize = new Vector3(20f, 1f, 20f),
                
                Gravity = new Vector3(0, -9.8f, 0)
            };
        }

        /// <summary>
        /// Creates a snow effect.
        /// </summary>
        public static ParticleEmitterSettings CreateSnow()
        {
            return new ParticleEmitterSettings
            {
                EmissionRate = 50f,
                MaxParticles = 500,
                Looping = true,
                
                MinVelocity = new Vector3(-0.5f, -1f, -0.5f),
                MaxVelocity = new Vector3(0.5f, -0.5f, 0.5f),
                
                MinLifetime = 5f,
                MaxLifetime = 10f,
                
                MinSize = 0.2f,
                MaxSize = 0.4f,
                MinEndSize = 0.2f,
                MaxEndSize = 0.4f,
                
                MinStartColor = new Color(240, 240, 255, 255),
                MaxStartColor = Color.White,
                MinEndColor = new Color(240, 240, 255, 200),
                MaxEndColor = Color.White,
                
                MinRotationSpeed = -0.5f,
                MaxRotationSpeed = 0.5f,
                
                Shape = EmissionShape.Box,
                ShapeSize = new Vector3(30f, 1f, 30f),
                
                Gravity = new Vector3(0, -0.5f, 0)
            };
        }

        /// <summary>
        /// Creates a healing/restoration effect.
        /// </summary>
        public static ParticleEmitterSettings CreateHealing()
        {
            return new ParticleEmitterSettings
            {
                EmissionRate = 40f,
                MaxParticles = 200,
                Looping = true,
                
                MinVelocity = new Vector3(-0.5f, 2f, -0.5f),
                MaxVelocity = new Vector3(0.5f, 4f, 0.5f),
                
                MinLifetime = 1f,
                MaxLifetime = 2f,
                
                MinSize = 0.3f,
                MaxSize = 0.6f,
                MinEndSize = 0.1f,
                MaxEndSize = 0.2f,
                
                MinStartColor = new Color(100, 255, 100, 255),
                MaxStartColor = new Color(150, 255, 150, 255),
                MinEndColor = new Color(50, 255, 50, 0),
                MaxEndColor = new Color(100, 255, 100, 0),
                
                MinRotationSpeed = -2f,
                MaxRotationSpeed = 2f,
                
                Shape = EmissionShape.Circle,
                ShapeRadius = 0.8f,
                
                Gravity = new Vector3(0, 1f, 0)
            };
        }

        /// <summary>
        /// Creates a poison/toxic effect.
        /// </summary>
        public static ParticleEmitterSettings CreatePoison()
        {
            return new ParticleEmitterSettings
            {
                EmissionRate = 25f,
                MaxParticles = 150,
                Looping = true,
                
                MinVelocity = new Vector3(-0.3f, 0.5f, -0.3f),
                MaxVelocity = new Vector3(0.3f, 1.5f, 0.3f),
                
                MinLifetime = 1.5f,
                MaxLifetime = 3f,
                
                MinSize = 0.4f,
                MaxSize = 0.8f,
                MinEndSize = 0.8f,
                MaxEndSize = 1.5f,
                
                MinStartColor = new Color(100, 255, 50, 200),
                MaxStartColor = new Color(150, 255, 100, 255),
                MinEndColor = new Color(50, 200, 25, 0),
                MaxEndColor = new Color(100, 255, 50, 0),
                
                MinRotationSpeed = -1f,
                MaxRotationSpeed = 1f,
                
                Shape = EmissionShape.Circle,
                ShapeRadius = 0.6f,
                
                Gravity = new Vector3(0, 0.2f, 0)
            };
        }

        /// <summary>
        /// Creates a steam effect.
        /// </summary>
        public static ParticleEmitterSettings CreateSteam()
        {
            return new ParticleEmitterSettings
            {
                EmissionRate = 30f,
                MaxParticles = 100,
                Looping = true,
                
                MinVelocity = new Vector3(-0.5f, 2f, -0.5f),
                MaxVelocity = new Vector3(0.5f, 3f, 0.5f),
                
                MinLifetime = 1f,
                MaxLifetime = 2f,
                
                MinSize = 0.5f,
                MaxSize = 1f,
                MinEndSize = 2f,
                MaxEndSize = 3f,
                
                MinStartColor = new Color(220, 220, 220, 200),
                MaxStartColor = new Color(255, 255, 255, 255),
                MinEndColor = new Color(200, 200, 200, 0),
                MaxEndColor = new Color(240, 240, 240, 0),
                
                MinRotationSpeed = -0.8f,
                MaxRotationSpeed = 0.8f,
                
                Shape = EmissionShape.Circle,
                ShapeRadius = 0.2f,
                
                Gravity = new Vector3(0, 1f, 0)
            };
        }

        /// <summary>
        /// Creates a dust cloud effect.
        /// </summary>
        public static ParticleEmitterSettings CreateDust()
        {
            return new ParticleEmitterSettings
            {
                EmissionRate = 100f,
                MaxParticles = 300,
                Looping = false,
                Duration = 0.2f,
                
                MinVelocity = new Vector3(-5f, 0f, -5f),
                MaxVelocity = new Vector3(5f, 3f, 5f),
                
                MinLifetime = 0.5f,
                MaxLifetime = 1.5f,
                
                MinSize = 0.5f,
                MaxSize = 1f,
                MinEndSize = 1.5f,
                MaxEndSize = 2.5f,
                
                MinStartColor = new Color(180, 150, 120, 200),
                MaxStartColor = new Color(200, 170, 140, 255),
                MinEndColor = new Color(160, 130, 100, 0),
                MaxEndColor = new Color(180, 150, 120, 0),
                
                MinRotationSpeed = -1f,
                MaxRotationSpeed = 1f,
                
                Shape = EmissionShape.Circle,
                ShapeRadius = 0.5f,
                
                Gravity = new Vector3(0, -2f, 0)
            };
        }

        /// <summary>
        /// Creates a waterfall/splash effect.
        /// </summary>
        public static ParticleEmitterSettings CreateWaterSplash()
        {
            return new ParticleEmitterSettings
            {
                EmissionRate = 200f,
                MaxParticles = 400,
                Looping = false,
                Duration = 0.3f,
                
                MinVelocity = new Vector3(-3f, 5f, -3f),
                MaxVelocity = new Vector3(3f, 10f, 3f),
                
                MinLifetime = 0.5f,
                MaxLifetime = 1.5f,
                
                MinSize = 0.2f,
                MaxSize = 0.4f,
                MinEndSize = 0.1f,
                MaxEndSize = 0.2f,
                
                MinStartColor = new Color(100, 150, 255, 255),
                MaxStartColor = new Color(150, 200, 255, 255),
                MinEndColor = new Color(100, 150, 255, 0),
                MaxEndColor = new Color(150, 200, 255, 100),
                
                MinRotationSpeed = 0f,
                MaxRotationSpeed = 0f,
                
                Shape = EmissionShape.Circle,
                ShapeRadius = 0.3f,
                
                Gravity = new Vector3(0, -15f, 0)
            };
        }
    }
}
