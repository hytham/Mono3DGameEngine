using Microsoft.Xna.Framework;
using System;

namespace Mono3DGameEngine.Terrain
{
    /// <summary>
    /// Procedural terrain generation using various noise algorithms.
    /// </summary>
    public static class TerrainGenerator
    {
        /// <summary>
        /// Generates a heightmap using Perlin noise.
        /// </summary>
        /// <param name="width">Width of the heightmap.</param>
        /// <param name="height">Height of the heightmap.</param>
        /// <param name="scale">Scale of the noise (larger = more stretched out features).</param>
        /// <param name="octaves">Number of noise layers to combine.</param>
        /// <param name="persistence">How much each octave contributes (0-1).</param>
        /// <param name="lacunarity">Frequency multiplier for each octave.</param>
        /// <param name="seed">Random seed for consistent generation.</param>
        /// <returns>Generated heightmap.</returns>
        public static float[,] GeneratePerlinNoise(int width, int height, float scale = 50f, 
            int octaves = 4, float persistence = 0.5f, float lacunarity = 2f, int? seed = null)
        {
            float[,] heightMap = new float[width, height];
            Random random = seed.HasValue ? new Random(seed.Value) : new Random();

            // Generate random offsets for each octave
            Vector2[] octaveOffsets = new Vector2[octaves];
            for (int i = 0; i < octaves; i++)
            {
                octaveOffsets[i] = new Vector2(
                    random.Next(-100000, 100000),
                    random.Next(-100000, 100000)
                );
            }

            float maxNoiseHeight = float.MinValue;
            float minNoiseHeight = float.MaxValue;

            // Generate noise
            for (int z = 0; z < height; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    float amplitude = 1f;
                    float frequency = 1f;
                    float noiseHeight = 0f;

                    for (int i = 0; i < octaves; i++)
                    {
                        float sampleX = (x + octaveOffsets[i].X) / scale * frequency;
                        float sampleZ = (z + octaveOffsets[i].Y) / scale * frequency;

                        float perlinValue = Perlin2D(sampleX, sampleZ);
                        noiseHeight += perlinValue * amplitude;

                        amplitude *= persistence;
                        frequency *= lacunarity;
                    }

                    heightMap[x, z] = noiseHeight;

                    if (noiseHeight > maxNoiseHeight)
                        maxNoiseHeight = noiseHeight;
                    if (noiseHeight < minNoiseHeight)
                        minNoiseHeight = noiseHeight;
                }
            }

            // Normalize to 0-1 range
            for (int z = 0; z < height; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    heightMap[x, z] = (heightMap[x, z] - minNoiseHeight) / (maxNoiseHeight - minNoiseHeight);
                }
            }

            return heightMap;
        }

        /// <summary>
        /// Generates a simple random heightmap.
        /// </summary>
        public static float[,] GenerateRandom(int width, int height, float minHeight = 0f, 
            float maxHeight = 1f, int? seed = null)
        {
            Random random = seed.HasValue ? new Random(seed.Value) : new Random();
            float[,] heightMap = new float[width, height];

            for (int z = 0; z < height; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    heightMap[x, z] = MathHelper.Lerp(minHeight, maxHeight, (float)random.NextDouble());
                }
            }

            return heightMap;
        }

        /// <summary>
        /// Generates a mountainous terrain using fractal noise.
        /// </summary>
        public static float[,] GenerateMountains(int width, int height, float scale = 30f, 
            int octaves = 6, int? seed = null)
        {
            return GeneratePerlinNoise(width, height, scale, octaves, 0.6f, 2.2f, seed);
        }

        /// <summary>
        /// Generates rolling hills terrain.
        /// </summary>
        public static float[,] GenerateHills(int width, int height, float scale = 80f, 
            int octaves = 3, int? seed = null)
        {
            return GeneratePerlinNoise(width, height, scale, octaves, 0.4f, 1.8f, seed);
        }

        /// <summary>
        /// Generates a terrain with plateaus using stepped noise.
        /// </summary>
        public static float[,] GeneratePlateaus(int width, int height, float scale = 50f, 
            int steps = 5, int? seed = null)
        {
            float[,] heightMap = GeneratePerlinNoise(width, height, scale, 4, 0.5f, 2f, seed);

            // Apply step function
            for (int z = 0; z < height; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    float value = heightMap[x, z];
                    heightMap[x, z] = (float)Math.Floor(value * steps) / steps;
                }
            }

            return heightMap;
        }

        /// <summary>
        /// Generates an island-shaped terrain using radial gradients.
        /// </summary>
        public static float[,] GenerateIsland(int width, int height, float scale = 50f, 
            int octaves = 4, int? seed = null)
        {
            float[,] heightMap = GeneratePerlinNoise(width, height, scale, octaves, 0.5f, 2f, seed);

            // Apply radial gradient to create island shape
            float centerX = width / 2f;
            float centerZ = height / 2f;
            float maxDistance = Math.Min(width, height) / 2f;

            for (int z = 0; z < height; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    float dx = x - centerX;
                    float dz = z - centerZ;
                    float distance = (float)Math.Sqrt(dx * dx + dz * dz);
                    float gradient = Math.Max(0, 1 - (distance / maxDistance));
                    
                    // Apply gradient with smoothstep
                    gradient = gradient * gradient * (3 - 2 * gradient);
                    heightMap[x, z] *= gradient;
                }
            }

            return heightMap;
        }

        /// <summary>
        /// Applies erosion simulation to a heightmap.
        /// </summary>
        public static void ApplyErosion(float[,] heightMap, int iterations = 100, 
            float erosionStrength = 0.3f, int? seed = null)
        {
            Random random = seed.HasValue ? new Random(seed.Value) : new Random();
            int width = heightMap.GetLength(0);
            int height = heightMap.GetLength(1);

            for (int i = 0; i < iterations; i++)
            {
                // Pick random starting point
                int x = random.Next(0, width);
                int z = random.Next(0, height);

                // Simulate water droplet
                SimulateDroplet(heightMap, x, z, erosionStrength, random);
            }
        }

        private static void SimulateDroplet(float[,] heightMap, int startX, int startZ, 
            float erosionStrength, Random random)
        {
            int width = heightMap.GetLength(0);
            int height = heightMap.GetLength(1);

            int x = startX;
            int z = startZ;
            float sediment = 0f;

            for (int step = 0; step < 30; step++)
            {
                float currentHeight = heightMap[x, z];
                
                // Find lowest neighbor
                int lowestX = x;
                int lowestZ = z;
                float lowestHeight = currentHeight;

                for (int dz = -1; dz <= 1; dz++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dz == 0) continue;

                        int nx = x + dx;
                        int nz = z + dz;

                        if (nx >= 0 && nx < width && nz >= 0 && nz < height)
                        {
                            if (heightMap[nx, nz] < lowestHeight)
                            {
                                lowestX = nx;
                                lowestZ = nz;
                                lowestHeight = heightMap[nx, nz];
                            }
                        }
                    }
                }

                // If no lower neighbor, deposit sediment and stop
                if (lowestX == x && lowestZ == z)
                {
                    heightMap[x, z] += sediment * 0.5f;
                    break;
                }

                // Erode current position
                float erosion = Math.Min(erosionStrength * (currentHeight - lowestHeight), currentHeight);
                heightMap[x, z] -= erosion;
                sediment += erosion;

                // Move to lower neighbor
                x = lowestX;
                z = lowestZ;

                // Deposit some sediment
                float deposition = sediment * 0.1f;
                heightMap[x, z] += deposition;
                sediment -= deposition;
            }
        }

        /// <summary>
        /// Simple 2D Perlin noise implementation.
        /// </summary>
        private static float Perlin2D(float x, float z)
        {
            int xi = (int)Math.Floor(x);
            int zi = (int)Math.Floor(z);
            float xf = x - xi;
            float zf = z - zi;

            // Smooth interpolation
            float u = Fade(xf);
            float v = Fade(zf);

            // Hash coordinates of the 4 square corners
            int aa = Hash(Hash(xi) + zi);
            int ab = Hash(Hash(xi) + zi + 1);
            int ba = Hash(Hash(xi + 1) + zi);
            int bb = Hash(Hash(xi + 1) + zi + 1);

            // Blend results from corners
            float x1 = MathHelper.Lerp(Grad(aa, xf, zf), Grad(ba, xf - 1, zf), u);
            float x2 = MathHelper.Lerp(Grad(ab, xf, zf - 1), Grad(bb, xf - 1, zf - 1), u);

            return MathHelper.Lerp(x1, x2, v);
        }

        private static float Fade(float t)
        {
            return t * t * t * (t * (t * 6 - 15) + 10);
        }

        private static int Hash(int x)
        {
            x = (x << 13) ^ x;
            return (x * (x * x * 15731 + 789221) + 1376312589) & 0x7fffffff;
        }

        private static float Grad(int hash, float x, float z)
        {
            int h = hash & 3;
            float u = h < 2 ? x : z;
            float v = h < 2 ? z : x;
            return ((h & 1) == 0 ? u : -u) + ((h & 2) == 0 ? v : -v);
        }
    }
}
