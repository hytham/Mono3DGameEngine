using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;

namespace Mono3DGameEngine.Terrain
{
    /// <summary>
    /// Represents a 3D terrain with heightmap-based geometry, texture splatting, and LOD support.
    /// </summary>
    public class Terrain : IDisposable
    {
        private GraphicsDevice graphicsDevice;
        private float[,] heightMap;
        private VertexBuffer vertexBuffer;
        private IndexBuffer indexBuffer;
        private int width;
        private int height;
        private Vector3 position;
        private Vector3 scale;
        private BoundingBox boundingBox;
        private bool isDirty = true;

        /// <summary>
        /// Gets or sets the position of the terrain in world space.
        /// </summary>
        public Vector3 Position
        {
            get => position;
            set
            {
                position = value;
                UpdateBoundingBox();
            }
        }

        /// <summary>
        /// Gets or sets the scale of the terrain (X: width scale, Y: height scale, Z: depth scale).
        /// </summary>
        public Vector3 Scale
        {
            get => scale;
            set
            {
                scale = value;
                isDirty = true;
                UpdateBoundingBox();
            }
        }

        /// <summary>
        /// Gets the width of the terrain in vertices.
        /// </summary>
        public int Width => width;

        /// <summary>
        /// Gets the height of the terrain in vertices.
        /// </summary>
        public int Height => height;

        /// <summary>
        /// Gets the heightmap data.
        /// </summary>
        public float[,] HeightMap => heightMap;

        /// <summary>
        /// Gets the bounding box of the terrain.
        /// </summary>
        public BoundingBox BoundingBox => boundingBox;

        /// <summary>
        /// Gets or sets the material used for rendering the terrain.
        /// </summary>
        public TerrainMaterial Material { get; set; }

        public Terrain(GraphicsDevice graphicsDevice, int width, int height, Vector3? position = null, Vector3? scale = null)
        {
            this.graphicsDevice = graphicsDevice ?? throw new ArgumentNullException(nameof(graphicsDevice));
            this.width = width;
            this.height = height;
            this.position = position ?? Vector3.Zero;
            this.scale = scale ?? Vector3.One;
            
            heightMap = new float[width, height];
            InitializeBuffers();
            UpdateBoundingBox();
        }

        /// <summary>
        /// Creates a terrain from a heightmap array.
        /// </summary>
        public Terrain(GraphicsDevice graphicsDevice, float[,] heightMap, Vector3? position = null, Vector3? scale = null)
        {
            this.graphicsDevice = graphicsDevice ?? throw new ArgumentNullException(nameof(graphicsDevice));
            this.heightMap = heightMap ?? throw new ArgumentNullException(nameof(heightMap));
            this.width = heightMap.GetLength(0);
            this.height = heightMap.GetLength(1);
            this.position = position ?? Vector3.Zero;
            this.scale = scale ?? Vector3.One;
            
            InitializeBuffers();
            UpdateBoundingBox();
        }

        /// <summary>
        /// Sets the height at a specific position in the heightmap.
        /// </summary>
        public void SetHeight(int x, int z, float height)
        {
            if (x >= 0 && x < width && z >= 0 && z < height)
            {
                heightMap[x, z] = height;
                isDirty = true;
            }
        }

        /// <summary>
        /// Gets the height at a specific position in the heightmap.
        /// </summary>
        public float GetHeight(int x, int z)
        {
            if (x >= 0 && x < width && z >= 0 && z < height)
            {
                return heightMap[x, z];
            }
            return 0f;
        }

        /// <summary>
        /// Gets the interpolated height at a world position.
        /// </summary>
        public float GetHeightAtWorldPosition(float worldX, float worldZ)
        {
            // Convert world position to terrain space
            float terrainX = (worldX - position.X) / scale.X;
            float terrainZ = (worldZ - position.Z) / scale.Z;

            // Clamp to terrain bounds
            if (terrainX < 0 || terrainX >= width - 1 || terrainZ < 0 || terrainZ >= height - 1)
                return 0f;

            // Get the four surrounding points
            int x0 = (int)terrainX;
            int z0 = (int)terrainZ;
            int x1 = x0 + 1;
            int z1 = z0 + 1;

            // Calculate interpolation factors
            float fx = terrainX - x0;
            float fz = terrainZ - z0;

            // Bilinear interpolation
            float h00 = heightMap[x0, z0];
            float h10 = heightMap[x1, z0];
            float h01 = heightMap[x0, z1];
            float h11 = heightMap[x1, z1];

            float h0 = MathHelper.Lerp(h00, h10, fx);
            float h1 = MathHelper.Lerp(h01, h11, fx);
            float finalHeight = MathHelper.Lerp(h0, h1, fz);

            return position.Y + finalHeight * scale.Y;
        }

        /// <summary>
        /// Gets the normal at a specific position in the heightmap.
        /// </summary>
        public Vector3 GetNormal(int x, int z)
        {
            // Sample heights around the point
            float heightL = GetHeight(x - 1, z);
            float heightR = GetHeight(x + 1, z);
            float heightD = GetHeight(x, z - 1);
            float heightU = GetHeight(x, z + 1);

            // Calculate normal using finite differences
            Vector3 normal = new Vector3(heightL - heightR, 2.0f, heightD - heightU);
            normal.Normalize();

            return normal;
        }

        /// <summary>
        /// Updates the terrain mesh if the heightmap has been modified.
        /// </summary>
        public void Update()
        {
            if (isDirty)
            {
                RebuildBuffers();
                UpdateBoundingBox();
                isDirty = false;
            }
        }

        private void InitializeBuffers()
        {
            // Initialize with flat terrain
            RebuildBuffers();
        }

        private void RebuildBuffers()
        {
            // Dispose old buffers
            vertexBuffer?.Dispose();
            indexBuffer?.Dispose();

            // Create vertices
            var vertices = new VertexPositionNormalTexture[width * height];
            for (int z = 0; z < height; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    int index = z * width + x;
                    
                    Vector3 position = new Vector3(x * scale.X, heightMap[x, z] * scale.Y, z * scale.Z);
                    Vector3 normal = GetNormal(x, z);
                    Vector2 texCoord = new Vector2((float)x / (width - 1), (float)z / (height - 1));

                    vertices[index] = new VertexPositionNormalTexture(position, normal, texCoord);
                }
            }

            // Create indices for triangle strips
            int indexCount = (width - 1) * (height - 1) * 6;
            var indices = new int[indexCount];
            int counter = 0;

            for (int z = 0; z < height - 1; z++)
            {
                for (int x = 0; x < width - 1; x++)
                {
                    int topLeft = z * width + x;
                    int topRight = topLeft + 1;
                    int bottomLeft = (z + 1) * width + x;
                    int bottomRight = bottomLeft + 1;

                    // First triangle
                    indices[counter++] = topLeft;
                    indices[counter++] = bottomLeft;
                    indices[counter++] = topRight;

                    // Second triangle
                    indices[counter++] = topRight;
                    indices[counter++] = bottomLeft;
                    indices[counter++] = bottomRight;
                }
            }

            // Create buffers
            vertexBuffer = new VertexBuffer(graphicsDevice, typeof(VertexPositionNormalTexture), 
                vertices.Length, BufferUsage.WriteOnly);
            vertexBuffer.SetData(vertices);

            indexBuffer = new IndexBuffer(graphicsDevice, IndexElementSize.ThirtyTwoBits, 
                indices.Length, BufferUsage.WriteOnly);
            indexBuffer.SetData(indices);
        }

        private void UpdateBoundingBox()
        {
            Vector3 min = position;
            Vector3 max = position + new Vector3(width * scale.X, GetMaxHeight() * scale.Y, height * scale.Z);
            boundingBox = new BoundingBox(min, max);
        }

        private float GetMaxHeight()
        {
            float maxHeight = float.MinValue;
            for (int z = 0; z < height; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (heightMap[x, z] > maxHeight)
                        maxHeight = heightMap[x, z];
                }
            }
            return maxHeight;
        }

        /// <summary>
        /// Renders the terrain using the specified effect.
        /// </summary>
        public void Draw(Effect effect, Matrix world, Matrix view, Matrix projection)
        {
            if (vertexBuffer == null || indexBuffer == null)
                return;

            Matrix worldMatrix = Matrix.CreateTranslation(position) * world;

            // Set effect parameters
            if (effect is BasicEffect basicEffect)
            {
                basicEffect.World = worldMatrix;
                basicEffect.View = view;
                basicEffect.Projection = projection;
                basicEffect.EnableDefaultLighting();
            }
            else if (effect.Parameters["World"] != null)
            {
                effect.Parameters["World"].SetValue(worldMatrix);
                effect.Parameters["View"]?.SetValue(view);
                effect.Parameters["Projection"]?.SetValue(projection);
            }

            // Set buffers
            graphicsDevice.SetVertexBuffer(vertexBuffer);
            graphicsDevice.Indices = indexBuffer;

            // Draw
            foreach (EffectPass pass in effect.CurrentTechnique.Passes)
            {
                pass.Apply();
                graphicsDevice.DrawIndexedPrimitives(
                    PrimitiveType.TriangleList,
                    0,
                    0,
                    indexBuffer.IndexCount / 3);
            }
        }

        /// <summary>
        /// Renders the terrain using its material.
        /// </summary>
        public void Draw(Matrix world, Matrix view, Matrix projection)
        {
            if (Material?.Effect != null)
            {
                Draw(Material.Effect, world, view, projection);
            }
        }

        public void Dispose()
        {
            vertexBuffer?.Dispose();
            indexBuffer?.Dispose();
            Material?.Dispose();
        }
    }
}
