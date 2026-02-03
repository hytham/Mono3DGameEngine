using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;

namespace Mono3DGameEngine.Terrain
{
    /// <summary>
    /// Specialized material for terrain rendering with texture splatting support.
    /// </summary>
    public class TerrainMaterial : IDisposable
    {
        private Effect effect;
        private Texture2D splatMap;
        private Texture2D[] textures;
        private float[] textureScales;
        private bool useTextureSplatting;

        /// <summary>
        /// Gets or sets the effect used for rendering.
        /// </summary>
        public Effect Effect
        {
            get => effect;
            set => effect = value;
        }

        /// <summary>
        /// Gets or sets the splat map texture (R, G, B, A channels define texture blending).
        /// </summary>
        public Texture2D SplatMap
        {
            get => splatMap;
            set => splatMap = value;
        }

        /// <summary>
        /// Gets or sets whether texture splatting is enabled.
        /// </summary>
        public bool UseTextureSplatting
        {
            get => useTextureSplatting;
            set => useTextureSplatting = value;
        }

        /// <summary>
        /// Ambient color for lighting.
        /// </summary>
        public Color AmbientColor { get; set; } = Color.White;

        /// <summary>
        /// Diffuse color for the terrain.
        /// </summary>
        public Color DiffuseColor { get; set; } = Color.Gray;

        /// <summary>
        /// Specular color for lighting.
        /// </summary>
        public Color SpecularColor { get; set; } = Color.White;

        /// <summary>
        /// Specular power (shininess).
        /// </summary>
        public float SpecularPower { get; set; } = 16f;

        public TerrainMaterial(Effect effect)
        {
            this.effect = effect ?? throw new ArgumentNullException(nameof(effect));
            this.textures = new Texture2D[4]; // Support up to 4 textures
            this.textureScales = new float[4] { 1f, 1f, 1f, 1f };
        }

        /// <summary>
        /// Sets a texture for a specific channel (0-3 for R, G, B, A).
        /// </summary>
        public void SetTexture(int channel, Texture2D texture, float scale = 1f)
        {
            if (channel < 0 || channel >= 4)
                throw new ArgumentOutOfRangeException(nameof(channel), "Channel must be between 0 and 3.");

            textures[channel] = texture;
            textureScales[channel] = scale;
        }

        /// <summary>
        /// Gets the texture for a specific channel.
        /// </summary>
        public Texture2D GetTexture(int channel)
        {
            if (channel < 0 || channel >= 4)
                throw new ArgumentOutOfRangeException(nameof(channel), "Channel must be between 0 and 3.");

            return textures[channel];
        }

        /// <summary>
        /// Gets the texture scale for a specific channel.
        /// </summary>
        public float GetTextureScale(int channel)
        {
            if (channel < 0 || channel >= 4)
                throw new ArgumentOutOfRangeException(nameof(channel), "Channel must be between 0 and 3.");

            return textureScales[channel];
        }

        /// <summary>
        /// Applies material parameters to the effect before rendering.
        /// </summary>
        public void Apply()
        {
            if (effect == null)
                return;

            // Try to set common parameters
            if (effect is BasicEffect basicEffect)
            {
                basicEffect.DiffuseColor = DiffuseColor.ToVector3();
                basicEffect.SpecularColor = SpecularColor.ToVector3();
                basicEffect.SpecularPower = SpecularPower;
                basicEffect.AmbientLightColor = AmbientColor.ToVector3();
            }
            else
            {
                // Set custom effect parameters if they exist
                effect.Parameters["DiffuseColor"]?.SetValue(DiffuseColor.ToVector3());
                effect.Parameters["SpecularColor"]?.SetValue(SpecularColor.ToVector3());
                effect.Parameters["SpecularPower"]?.SetValue(SpecularPower);
                effect.Parameters["AmbientColor"]?.SetValue(AmbientColor.ToVector3());

                // Set texture splatting parameters
                if (useTextureSplatting)
                {
                    effect.Parameters["SplatMap"]?.SetValue(splatMap);
                    effect.Parameters["Texture0"]?.SetValue(textures[0]);
                    effect.Parameters["Texture1"]?.SetValue(textures[1]);
                    effect.Parameters["Texture2"]?.SetValue(textures[2]);
                    effect.Parameters["Texture3"]?.SetValue(textures[3]);
                    
                    effect.Parameters["TextureScale0"]?.SetValue(textureScales[0]);
                    effect.Parameters["TextureScale1"]?.SetValue(textureScales[1]);
                    effect.Parameters["TextureScale2"]?.SetValue(textureScales[2]);
                    effect.Parameters["TextureScale3"]?.SetValue(textureScales[3]);
                }
            }
        }

        public void Dispose()
        {
            // Note: We don't dispose textures as they might be shared
            // Effect disposal is also typically managed externally
        }
    }
}
