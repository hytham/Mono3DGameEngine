using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;

namespace Mono3DGameEngine.Terrain
{
    /// <summary>
    /// Represents a chunk of terrain for large-scale terrain systems with LOD support.
    /// </summary>
    public class TerrainChunk : IDisposable
    {
        private Terrain terrain;
        private Vector2 chunkPosition;
        private int lodLevel;
        private bool isVisible;

        /// <summary>
        /// Gets the terrain instance for this chunk.
        /// </summary>
        public Terrain Terrain => terrain;

        /// <summary>
        /// Gets or sets the chunk position in chunk coordinates.
        /// </summary>
        public Vector2 ChunkPosition
        {
            get => chunkPosition;
            set => chunkPosition = value;
        }

        /// <summary>
        /// Gets or sets the Level of Detail for this chunk.
        /// Higher values mean lower detail.
        /// </summary>
        public int LODLevel
        {
            get => lodLevel;
            set
            {
                if (lodLevel != value)
                {
                    lodLevel = value;
                    // LOD change would trigger mesh rebuild in a more advanced implementation
                }
            }
        }

        /// <summary>
        /// Gets or sets whether this chunk is visible and should be rendered.
        /// </summary>
        public bool IsVisible
        {
            get => isVisible;
            set => isVisible = value;
        }

        /// <summary>
        /// Gets the world position of this chunk.
        /// </summary>
        public Vector3 WorldPosition => terrain.Position;

        /// <summary>
        /// Gets the bounding box of this chunk.
        /// </summary>
        public BoundingBox BoundingBox => terrain.BoundingBox;

        public TerrainChunk(GraphicsDevice graphicsDevice, float[,] heightMap, 
            Vector2 chunkPosition, Vector3 worldPosition, Vector3 scale)
        {
            this.chunkPosition = chunkPosition;
            this.terrain = new Terrain(graphicsDevice, heightMap, worldPosition, scale);
            this.lodLevel = 0;
            this.isVisible = true;
        }

        /// <summary>
        /// Updates the chunk's visibility and LOD based on camera distance.
        /// </summary>
        public void UpdateLOD(Vector3 cameraPosition, float[] lodDistances)
        {
            if (lodDistances == null || lodDistances.Length == 0)
                return;

            float distance = Vector3.Distance(cameraPosition, WorldPosition + 
                new Vector3(terrain.Width * terrain.Scale.X * 0.5f, 0, 
                           terrain.Height * terrain.Scale.Z * 0.5f));

            // Determine LOD level based on distance
            int newLodLevel = lodDistances.Length;
            for (int i = 0; i < lodDistances.Length; i++)
            {
                if (distance < lodDistances[i])
                {
                    newLodLevel = i;
                    break;
                }
            }

            // Update visibility (chunks beyond max distance are hidden)
            IsVisible = newLodLevel < lodDistances.Length;
            
            if (IsVisible)
            {
                LODLevel = newLodLevel;
            }
        }

        /// <summary>
        /// Updates the chunk.
        /// </summary>
        public void Update()
        {
            terrain.Update();
        }

        /// <summary>
        /// Draws the chunk if it's visible.
        /// </summary>
        public void Draw(Effect effect, Matrix world, Matrix view, Matrix projection)
        {
            if (isVisible)
            {
                terrain.Draw(effect, world, view, projection);
            }
        }

        /// <summary>
        /// Draws the chunk using its material if it's visible.
        /// </summary>
        public void Draw(Matrix world, Matrix view, Matrix projection)
        {
            if (isVisible)
            {
                terrain.Draw(world, view, projection);
            }
        }

        public void Dispose()
        {
            terrain?.Dispose();
        }
    }
}
