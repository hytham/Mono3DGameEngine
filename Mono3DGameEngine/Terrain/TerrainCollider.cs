using Microsoft.Xna.Framework;
using System;

namespace Mono3DGameEngine.Terrain
{
    /// <summary>
    /// Provides collision detection for terrain.
    /// </summary>
    public class TerrainCollider
    {
        private Terrain terrain;

        /// <summary>
        /// Gets the associated terrain.
        /// </summary>
        public Terrain Terrain => terrain;

        public TerrainCollider(Terrain terrain)
        {
            this.terrain = terrain ?? throw new ArgumentNullException(nameof(terrain));
        }

        /// <summary>
        /// Checks if a point is above the terrain surface.
        /// </summary>
        public bool IsAboveTerrain(Vector3 point, out float terrainHeight)
        {
            terrainHeight = terrain.GetHeightAtWorldPosition(point.X, point.Z);
            return point.Y > terrainHeight;
        }

        /// <summary>
        /// Gets the distance from a point to the terrain surface (positive if above, negative if below).
        /// </summary>
        public float GetDistanceToTerrain(Vector3 point)
        {
            float terrainHeight = terrain.GetHeightAtWorldPosition(point.X, point.Z);
            return point.Y - terrainHeight;
        }

        /// <summary>
        /// Clamps a point to be on or above the terrain surface with an optional offset.
        /// </summary>
        public Vector3 ClampToTerrain(Vector3 point, float offset = 0f)
        {
            float terrainHeight = terrain.GetHeightAtWorldPosition(point.X, point.Z);
            return new Vector3(point.X, Math.Max(point.Y, terrainHeight + offset), point.Z);
        }

        /// <summary>
        /// Performs a raycast against the terrain.
        /// </summary>
        /// <param name="ray">The ray to cast.</param>
        /// <param name="hitPoint">The point where the ray hit the terrain.</param>
        /// <param name="maxDistance">Maximum distance to check.</param>
        /// <returns>True if the ray hit the terrain.</returns>
        public bool Raycast(Ray ray, out Vector3 hitPoint, float maxDistance = 1000f)
        {
            hitPoint = Vector3.Zero;

            // Check if ray intersects terrain bounding box first
            float? distance = ray.Intersects(terrain.BoundingBox);
            if (!distance.HasValue || distance.Value > maxDistance)
                return false;

            // Sample along the ray to find intersection
            float stepSize = 0.5f;
            float currentDistance = Math.Max(0, distance.Value);

            while (currentDistance < maxDistance)
            {
                Vector3 point = ray.Position + ray.Direction * currentDistance;
                float terrainHeight = terrain.GetHeightAtWorldPosition(point.X, point.Z);

                if (point.Y <= terrainHeight)
                {
                    // Found intersection, refine the position
                    hitPoint = new Vector3(point.X, terrainHeight, point.Z);
                    return true;
                }

                currentDistance += stepSize;
            }

            return false;
        }

        /// <summary>
        /// Checks if a sphere intersects with the terrain.
        /// </summary>
        public bool IntersectsSphere(BoundingSphere sphere)
        {
            // Check bounding box first for early out
            if (!terrain.BoundingBox.Intersects(sphere))
                return false;

            // Check if sphere center is within terrain bounds
            Vector3 center = sphere.Center;
            float terrainHeight = terrain.GetHeightAtWorldPosition(center.X, center.Z);

            // Check if sphere is close to terrain surface
            return Math.Abs(center.Y - terrainHeight) <= sphere.Radius;
        }

        /// <summary>
        /// Checks if a bounding box intersects with the terrain.
        /// </summary>
        public bool IntersectsBox(BoundingBox box)
        {
            // Check if boxes overlap
            if (!terrain.BoundingBox.Intersects(box))
                return false;

            // Sample terrain heights at box corners to detect intersection
            Vector3[] corners = box.GetCorners();
            
            foreach (Vector3 corner in corners)
            {
                float terrainHeight = terrain.GetHeightAtWorldPosition(corner.X, corner.Z);
                if (corner.Y <= terrainHeight && corner.Y >= terrain.Position.Y)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Gets the normal vector at a world position on the terrain.
        /// </summary>
        public Vector3 GetNormalAtWorldPosition(float worldX, float worldZ)
        {
            // Convert to terrain space
            float terrainX = (worldX - terrain.Position.X) / terrain.Scale.X;
            float terrainZ = (worldZ - terrain.Position.Z) / terrain.Scale.Z;

            // Clamp to terrain bounds
            int x = (int)MathHelper.Clamp(terrainX, 0, terrain.Width - 1);
            int z = (int)MathHelper.Clamp(terrainZ, 0, terrain.Height - 1);

            return terrain.GetNormal(x, z);
        }

        /// <summary>
        /// Projects a point onto the terrain surface.
        /// </summary>
        public Vector3 ProjectOntoTerrain(Vector3 point)
        {
            float terrainHeight = terrain.GetHeightAtWorldPosition(point.X, point.Z);
            return new Vector3(point.X, terrainHeight, point.Z);
        }

        /// <summary>
        /// Checks if a world position is within the terrain bounds.
        /// </summary>
        public bool IsInBounds(Vector3 worldPosition)
        {
            return worldPosition.X >= terrain.Position.X &&
                   worldPosition.X <= terrain.Position.X + terrain.Width * terrain.Scale.X &&
                   worldPosition.Z >= terrain.Position.Z &&
                   worldPosition.Z <= terrain.Position.Z + terrain.Height * terrain.Scale.Z;
        }
    }
}
