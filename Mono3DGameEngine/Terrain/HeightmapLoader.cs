using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.IO;

namespace Mono3DGameEngine.Terrain
{
    /// <summary>
    /// Utility class for loading terrain heightmaps from various sources.
    /// </summary>
    public static class HeightmapLoader
    {
        /// <summary>
        /// Loads a heightmap from a texture (grayscale image).
        /// </summary>
        /// <param name="texture">The texture containing height data (brightness = height).</param>
        /// <param name="heightScale">Scale factor for height values (0-1 range will be multiplied by this).</param>
        /// <returns>2D array of height values.</returns>
        public static float[,] LoadFromTexture(Texture2D texture, float heightScale = 1.0f)
        {
            if (texture == null)
                throw new ArgumentNullException(nameof(texture));

            int width = texture.Width;
            int height = texture.Height;
            float[,] heightMap = new float[width, height];

            Color[] colorData = new Color[width * height];
            texture.GetData(colorData);

            for (int z = 0; z < height; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    int index = z * width + x;
                    Color color = colorData[index];
                    
                    // Convert RGB to grayscale (luminance method)
                    float heightValue = (color.R * 0.299f + color.G * 0.587f + color.B * 0.114f) / 255.0f;
                    heightMap[x, z] = heightValue * heightScale;
                }
            }

            return heightMap;
        }

        /// <summary>
        /// Loads a heightmap from a texture file.
        /// </summary>
        /// <param name="graphicsDevice">Graphics device for texture loading.</param>
        /// <param name="filePath">Path to the heightmap image file.</param>
        /// <param name="heightScale">Scale factor for height values.</param>
        /// <returns>2D array of height values.</returns>
        public static float[,] LoadFromFile(GraphicsDevice graphicsDevice, string filePath, float heightScale = 1.0f)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException($"Heightmap file not found: {filePath}");

            using (FileStream fileStream = new FileStream(filePath, FileMode.Open))
            {
                Texture2D texture = Texture2D.FromStream(graphicsDevice, fileStream);
                float[,] heightMap = LoadFromTexture(texture, heightScale);
                texture.Dispose();
                return heightMap;
            }
        }

        /// <summary>
        /// Loads a heightmap from raw height data (16-bit format).
        /// </summary>
        /// <param name="filePath">Path to the raw height data file.</param>
        /// <param name="width">Width of the heightmap.</param>
        /// <param name="height">Height of the heightmap.</param>
        /// <param name="heightScale">Scale factor for height values.</param>
        /// <returns>2D array of height values.</returns>
        public static float[,] LoadFromRaw16(string filePath, int width, int height, float heightScale = 1.0f)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException($"Raw heightmap file not found: {filePath}");

            float[,] heightMap = new float[width, height];
            byte[] rawData = File.ReadAllBytes(filePath);

            if (rawData.Length < width * height * 2)
                throw new InvalidDataException("Raw file does not contain enough data for specified dimensions.");

            for (int z = 0; z < height; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    int byteIndex = (z * width + x) * 2;
                    ushort heightValue = BitConverter.ToUInt16(rawData, byteIndex);
                    heightMap[x, z] = (heightValue / 65535.0f) * heightScale;
                }
            }

            return heightMap;
        }

        /// <summary>
        /// Creates a flat heightmap with all values at the specified height.
        /// </summary>
        public static float[,] CreateFlat(int width, int height, float flatHeight = 0.0f)
        {
            float[,] heightMap = new float[width, height];
            
            for (int z = 0; z < height; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    heightMap[x, z] = flatHeight;
                }
            }

            return heightMap;
        }

        /// <summary>
        /// Smooths a heightmap using a simple averaging filter.
        /// </summary>
        public static void Smooth(float[,] heightMap, int iterations = 1)
        {
            int width = heightMap.GetLength(0);
            int height = heightMap.GetLength(1);

            for (int iter = 0; iter < iterations; iter++)
            {
                float[,] smoothed = new float[width, height];

                for (int z = 0; z < height; z++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        float sum = 0;
                        int count = 0;

                        // Average with neighbors
                        for (int dz = -1; dz <= 1; dz++)
                        {
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                int nx = x + dx;
                                int nz = z + dz;

                                if (nx >= 0 && nx < width && nz >= 0 && nz < height)
                                {
                                    sum += heightMap[nx, nz];
                                    count++;
                                }
                            }
                        }

                        smoothed[x, z] = sum / count;
                    }
                }

                // Copy smoothed values back
                Array.Copy(smoothed, heightMap, width * height);
            }
        }

        /// <summary>
        /// Normalizes heightmap values to the 0-1 range.
        /// </summary>
        public static void Normalize(float[,] heightMap)
        {
            int width = heightMap.GetLength(0);
            int height = heightMap.GetLength(1);

            float min = float.MaxValue;
            float max = float.MinValue;

            // Find min and max
            for (int z = 0; z < height; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    float value = heightMap[x, z];
                    if (value < min) min = value;
                    if (value > max) max = value;
                }
            }

            // Normalize
            float range = max - min;
            if (range > 0)
            {
                for (int z = 0; z < height; z++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        heightMap[x, z] = (heightMap[x, z] - min) / range;
                    }
                }
            }
        }
    }
}
