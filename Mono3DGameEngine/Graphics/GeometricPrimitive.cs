using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Mono3DGameEngine.Graphics;

/// <summary>
/// Helper class for creating geometric primitives
/// </summary>
public abstract class GeometricPrimitive : IDisposable
{
    protected VertexBuffer _vertexBuffer;
    protected IndexBuffer _indexBuffer;
    protected int _primitiveCount;
    protected GraphicsDevice _graphicsDevice;
    
    public void Draw(Effect effect)
    {
        _graphicsDevice.SetVertexBuffer(_vertexBuffer);
        _graphicsDevice.Indices = _indexBuffer;
        
        foreach (EffectPass pass in effect.CurrentTechnique.Passes)
        {
            pass.Apply();
            _graphicsDevice.DrawIndexedPrimitives(
                PrimitiveType.TriangleList,
                0, 0, _primitiveCount
            );
        }
    }
    
    public void Dispose()
    {
        _vertexBuffer?.Dispose();
        _indexBuffer?.Dispose();
    }
    
    public static GeometricPrimitive CreateCube(GraphicsDevice graphicsDevice, float size = 1.0f)
    {
        ValidateGraphicsDevice(graphicsDevice);
        ValidateDimension(size, nameof(size));
        return new CubePrimitive(graphicsDevice, size);
    }
    
    public static GeometricPrimitive CreateSphere(GraphicsDevice graphicsDevice, float radius = 1.0f, int tessellation = 16)
    {
        ValidateGraphicsDevice(graphicsDevice);
        ValidateDimension(radius, nameof(radius));
        if (tessellation < 3 || ((long)tessellation + 1) * (2L * tessellation + 1) > ushort.MaxValue + 1L)
            throw new ArgumentOutOfRangeException(nameof(tessellation), "Tessellation must be at least 3 and fit in a 16-bit index buffer.");
        return new SpherePrimitive(graphicsDevice, radius, tessellation);
    }
    
    public static GeometricPrimitive CreateCylinder(GraphicsDevice graphicsDevice, float height = 2.0f, float radius = 1.0f, int tessellation = 32)
    {
        ValidateDimensions(graphicsDevice, height, radius, tessellation);
        return new CylinderPrimitive(graphicsDevice, height, radius, tessellation);
    }
    
    public static GeometricPrimitive CreateCone(GraphicsDevice graphicsDevice, float height = 2.0f, float radius = 1.0f, int tessellation = 32)
    {
        ValidateDimensions(graphicsDevice, height, radius, tessellation);
        return new ConePrimitive(graphicsDevice, height, radius, tessellation);
    }
    
    public static GeometricPrimitive CreatePlane(GraphicsDevice graphicsDevice, float width = 10.0f, float depth = 10.0f)
    {
        ValidateGraphicsDevice(graphicsDevice);
        ValidateDimension(width, nameof(width));
        ValidateDimension(depth, nameof(depth));
        return new PlanePrimitive(graphicsDevice, width, depth);
    }

    private static void ValidateDimensions(GraphicsDevice graphicsDevice, float height, float radius, int tessellation)
    {
        ValidateGraphicsDevice(graphicsDevice);
        ValidateDimension(height, nameof(height));
        ValidateDimension(radius, nameof(radius));
        if (tessellation < 3 || tessellation > 16382)
            throw new ArgumentOutOfRangeException(nameof(tessellation), "Tessellation must be between 3 and 16382.");
    }

    private static void ValidateGraphicsDevice(GraphicsDevice graphicsDevice)
    {
        if (graphicsDevice == null)
            throw new ArgumentNullException(nameof(graphicsDevice));
    }

    private static void ValidateDimension(float value, string parameterName)
    {
        if (!float.IsFinite(value) || value <= 0f)
            throw new ArgumentOutOfRangeException(parameterName, "Dimensions must be finite and greater than zero.");
    }
}

// Cube Primitive
internal class CubePrimitive : GeometricPrimitive
{
    public CubePrimitive(GraphicsDevice graphicsDevice, float size)
    {
        _graphicsDevice = graphicsDevice;
        float s = size / 2.0f;
        
        VertexPositionNormalTexture[] vertices = new VertexPositionNormalTexture[24];
        
        // Front face
        vertices[0] = new VertexPositionNormalTexture(new Vector3(-s, -s, s), Vector3.Forward, new Vector2(0, 1));
        vertices[1] = new VertexPositionNormalTexture(new Vector3(s, -s, s), Vector3.Forward, new Vector2(1, 1));
        vertices[2] = new VertexPositionNormalTexture(new Vector3(s, s, s), Vector3.Forward, new Vector2(1, 0));
        vertices[3] = new VertexPositionNormalTexture(new Vector3(-s, s, s), Vector3.Forward, new Vector2(0, 0));
        
        // Back face
        vertices[4] = new VertexPositionNormalTexture(new Vector3(s, -s, -s), Vector3.Backward, new Vector2(0, 1));
        vertices[5] = new VertexPositionNormalTexture(new Vector3(-s, -s, -s), Vector3.Backward, new Vector2(1, 1));
        vertices[6] = new VertexPositionNormalTexture(new Vector3(-s, s, -s), Vector3.Backward, new Vector2(1, 0));
        vertices[7] = new VertexPositionNormalTexture(new Vector3(s, s, -s), Vector3.Backward, new Vector2(0, 0));
        
        // Top face
        vertices[8] = new VertexPositionNormalTexture(new Vector3(-s, s, s), Vector3.Up, new Vector2(0, 1));
        vertices[9] = new VertexPositionNormalTexture(new Vector3(s, s, s), Vector3.Up, new Vector2(1, 1));
        vertices[10] = new VertexPositionNormalTexture(new Vector3(s, s, -s), Vector3.Up, new Vector2(1, 0));
        vertices[11] = new VertexPositionNormalTexture(new Vector3(-s, s, -s), Vector3.Up, new Vector2(0, 0));
        
        // Bottom face
        vertices[12] = new VertexPositionNormalTexture(new Vector3(-s, -s, -s), Vector3.Down, new Vector2(0, 1));
        vertices[13] = new VertexPositionNormalTexture(new Vector3(s, -s, -s), Vector3.Down, new Vector2(1, 1));
        vertices[14] = new VertexPositionNormalTexture(new Vector3(s, -s, s), Vector3.Down, new Vector2(1, 0));
        vertices[15] = new VertexPositionNormalTexture(new Vector3(-s, -s, s), Vector3.Down, new Vector2(0, 0));
        
        // Left face
        vertices[16] = new VertexPositionNormalTexture(new Vector3(-s, -s, -s), Vector3.Left, new Vector2(0, 1));
        vertices[17] = new VertexPositionNormalTexture(new Vector3(-s, -s, s), Vector3.Left, new Vector2(1, 1));
        vertices[18] = new VertexPositionNormalTexture(new Vector3(-s, s, s), Vector3.Left, new Vector2(1, 0));
        vertices[19] = new VertexPositionNormalTexture(new Vector3(-s, s, -s), Vector3.Left, new Vector2(0, 0));
        
        // Right face
        vertices[20] = new VertexPositionNormalTexture(new Vector3(s, -s, s), Vector3.Right, new Vector2(0, 1));
        vertices[21] = new VertexPositionNormalTexture(new Vector3(s, -s, -s), Vector3.Right, new Vector2(1, 1));
        vertices[22] = new VertexPositionNormalTexture(new Vector3(s, s, -s), Vector3.Right, new Vector2(1, 0));
        vertices[23] = new VertexPositionNormalTexture(new Vector3(s, s, s), Vector3.Right, new Vector2(0, 0));
        
        ushort[] indices = new ushort[36];
        for (int i = 0; i < 6; i++)
        {
            indices[i * 6 + 0] = (ushort)(i * 4 + 0);
            indices[i * 6 + 1] = (ushort)(i * 4 + 1);
            indices[i * 6 + 2] = (ushort)(i * 4 + 2);
            indices[i * 6 + 3] = (ushort)(i * 4 + 0);
            indices[i * 6 + 4] = (ushort)(i * 4 + 2);
            indices[i * 6 + 5] = (ushort)(i * 4 + 3);
        }
        
        _vertexBuffer = new VertexBuffer(graphicsDevice, typeof(VertexPositionNormalTexture), vertices.Length, BufferUsage.WriteOnly);
        _vertexBuffer.SetData(vertices);
        
        _indexBuffer = new IndexBuffer(graphicsDevice, IndexElementSize.SixteenBits, indices.Length, BufferUsage.WriteOnly);
        _indexBuffer.SetData(indices);
        
        _primitiveCount = indices.Length / 3;
    }
}

// Sphere Primitive
internal class SpherePrimitive : GeometricPrimitive
{
    public SpherePrimitive(GraphicsDevice graphicsDevice, float radius, int tessellation)
    {
        _graphicsDevice = graphicsDevice;
        
        if (tessellation < 3)
            tessellation = 3;
        
        int verticalSegments = tessellation;
        int horizontalSegments = tessellation * 2;
        
        var vertices = new System.Collections.Generic.List<VertexPositionNormalTexture>();
        
        for (int i = 0; i <= verticalSegments; i++)
        {
            float v = 1.0f - (float)i / verticalSegments;
            float latitude = (i * MathHelper.Pi / verticalSegments) - MathHelper.PiOver2;
            float dy = (float)Math.Sin(latitude);
            float dxz = (float)Math.Cos(latitude);
            
            for (int j = 0; j <= horizontalSegments; j++)
            {
                float u = (float)j / horizontalSegments;
                float longitude = j * MathHelper.TwoPi / horizontalSegments;
                float dx = (float)Math.Sin(longitude);
                float dz = (float)Math.Cos(longitude);
                
                Vector3 normal = new Vector3(dx * dxz, dy, dz * dxz);
                Vector3 position = normal * radius;
                Vector2 texCoord = new Vector2(u, v);
                
                vertices.Add(new VertexPositionNormalTexture(position, normal, texCoord));
            }
        }
        
        var indices = new System.Collections.Generic.List<ushort>();
        int stride = horizontalSegments + 1;
        
        for (int i = 0; i < verticalSegments; i++)
        {
            for (int j = 0; j <= horizontalSegments; j++)
            {
                int nextI = i + 1;
                int nextJ = (j + 1) % stride;
                
                indices.Add((ushort)(i * stride + j));
                indices.Add((ushort)(i * stride + nextJ));
                indices.Add((ushort)(nextI * stride + j));
                
                indices.Add((ushort)(i * stride + nextJ));
                indices.Add((ushort)(nextI * stride + nextJ));
                indices.Add((ushort)(nextI * stride + j));
            }
        }
        
        _vertexBuffer = new VertexBuffer(graphicsDevice, typeof(VertexPositionNormalTexture), vertices.Count, BufferUsage.WriteOnly);
        _vertexBuffer.SetData(vertices.ToArray());
        
        _indexBuffer = new IndexBuffer(graphicsDevice, IndexElementSize.SixteenBits, indices.Count, BufferUsage.WriteOnly);
        _indexBuffer.SetData(indices.ToArray());
        
        _primitiveCount = indices.Count / 3;
    }
}

internal class CylinderPrimitive : GeometricPrimitive
{
    public CylinderPrimitive(GraphicsDevice graphicsDevice, float height, float radius, int tessellation)
    {
        _graphicsDevice = graphicsDevice;

        float halfHeight = height / 2f;
        var vertices = new System.Collections.Generic.List<VertexPositionNormalTexture>(4 * tessellation + 6);
        var indices = new System.Collections.Generic.List<ushort>(12 * tessellation);

        for (int i = 0; i <= tessellation; i++)
        {
            float angle = i * MathHelper.TwoPi / tessellation;
            float x = (float)Math.Sin(angle);
            float z = (float)Math.Cos(angle);
            Vector3 normal = new Vector3(x, 0f, z);
            float u = (float)i / tessellation;

            vertices.Add(new VertexPositionNormalTexture(
                new Vector3(x * radius, -halfHeight, z * radius), normal, new Vector2(u, 1f)));
            vertices.Add(new VertexPositionNormalTexture(
                new Vector3(x * radius, halfHeight, z * radius), normal, new Vector2(u, 0f)));
        }

        for (int i = 0; i < tessellation; i++)
        {
            int bottom = i * 2;
            int nextBottom = bottom + 2;
            indices.Add((ushort)bottom);
            indices.Add((ushort)nextBottom);
            indices.Add((ushort)(bottom + 1));
            indices.Add((ushort)nextBottom);
            indices.Add((ushort)(nextBottom + 1));
            indices.Add((ushort)(bottom + 1));
        }

        AddCap(vertices, indices, tessellation, radius, -halfHeight, false);
        AddCap(vertices, indices, tessellation, radius, halfHeight, true);

        _vertexBuffer = new VertexBuffer(graphicsDevice, typeof(VertexPositionNormalTexture), vertices.Count, BufferUsage.WriteOnly);
        _vertexBuffer.SetData(vertices.ToArray());
        _indexBuffer = new IndexBuffer(graphicsDevice, IndexElementSize.SixteenBits, indices.Count, BufferUsage.WriteOnly);
        _indexBuffer.SetData(indices.ToArray());
        _primitiveCount = indices.Count / 3;
    }

    private static void AddCap(
        System.Collections.Generic.List<VertexPositionNormalTexture> vertices,
        System.Collections.Generic.List<ushort> indices,
        int tessellation,
        float radius,
        float y,
        bool top)
    {
        ushort centerIndex = (ushort)vertices.Count;
        Vector3 normal = top ? Vector3.Up : Vector3.Down;
        vertices.Add(new VertexPositionNormalTexture(Vector3.Up * y, normal, new Vector2(0.5f, 0.5f)));
        ushort rimStart = (ushort)vertices.Count;

        for (int i = 0; i <= tessellation; i++)
        {
            float angle = i * MathHelper.TwoPi / tessellation;
            float x = (float)Math.Sin(angle);
            float z = (float)Math.Cos(angle);
            vertices.Add(new VertexPositionNormalTexture(
                new Vector3(x * radius, y, z * radius),
                normal,
                new Vector2(0.5f + x * 0.5f, 0.5f - z * 0.5f)));
        }

        for (int i = 0; i < tessellation; i++)
        {
            ushort current = (ushort)(rimStart + i);
            ushort next = (ushort)(rimStart + i + 1);
            indices.Add(centerIndex);
            indices.Add(top ? current : next);
            indices.Add(top ? next : current);
        }
    }
}

internal class ConePrimitive : GeometricPrimitive
{
    public ConePrimitive(GraphicsDevice graphicsDevice, float height, float radius, int tessellation)
    {
        _graphicsDevice = graphicsDevice;

        float halfHeight = height / 2f;
        var vertices = new System.Collections.Generic.List<VertexPositionNormalTexture>(3 * tessellation + 2);
        var indices = new System.Collections.Generic.List<ushort>(6 * tessellation);
        float normalY = radius / (float)Math.Sqrt(height * height + radius * radius);
        float normalRadius = height / (float)Math.Sqrt(height * height + radius * radius);

        for (int i = 0; i < tessellation; i++)
        {
            float angle = i * MathHelper.TwoPi / tessellation;
            float nextAngle = (i + 1) * MathHelper.TwoPi / tessellation;
            float middleAngle = (angle + nextAngle) / 2f;
            float x = (float)Math.Sin(angle);
            float z = (float)Math.Cos(angle);
            float nextX = (float)Math.Sin(nextAngle);
            float nextZ = (float)Math.Cos(nextAngle);
            Vector3 normal = new Vector3(
                (float)Math.Sin(middleAngle) * normalRadius,
                normalY,
                (float)Math.Cos(middleAngle) * normalRadius);

            ushort first = (ushort)vertices.Count;
            vertices.Add(new VertexPositionNormalTexture(new Vector3(x * radius, -halfHeight, z * radius), normal, new Vector2((float)i / tessellation, 1f)));
            vertices.Add(new VertexPositionNormalTexture(new Vector3(nextX * radius, -halfHeight, nextZ * radius), normal, new Vector2((float)(i + 1) / tessellation, 1f)));
            vertices.Add(new VertexPositionNormalTexture(new Vector3(0f, halfHeight, 0f), normal, new Vector2(((float)i + 0.5f) / tessellation, 0f)));
            indices.Add(first);
            indices.Add((ushort)(first + 1));
            indices.Add((ushort)(first + 2));
        }

        ushort centerIndex = (ushort)vertices.Count;
        ushort rimStart = (ushort)(centerIndex + 1);
        vertices.Add(new VertexPositionNormalTexture(new Vector3(0f, -halfHeight, 0f), Vector3.Down, new Vector2(0.5f, 0.5f)));
        for (int i = 0; i <= tessellation; i++)
        {
            float angle = i * MathHelper.TwoPi / tessellation;
            float x = (float)Math.Sin(angle);
            float z = (float)Math.Cos(angle);
            vertices.Add(new VertexPositionNormalTexture(
                new Vector3(x * radius, -halfHeight, z * radius),
                Vector3.Down,
                new Vector2(0.5f + x * 0.5f, 0.5f - z * 0.5f)));
        }

        for (int i = 0; i < tessellation; i++)
        {
            indices.Add(centerIndex);
            indices.Add((ushort)(rimStart + i + 1));
            indices.Add((ushort)(rimStart + i));
        }

        _vertexBuffer = new VertexBuffer(graphicsDevice, typeof(VertexPositionNormalTexture), vertices.Count, BufferUsage.WriteOnly);
        _vertexBuffer.SetData(vertices.ToArray());
        _indexBuffer = new IndexBuffer(graphicsDevice, IndexElementSize.SixteenBits, indices.Count, BufferUsage.WriteOnly);
        _indexBuffer.SetData(indices.ToArray());
        _primitiveCount = indices.Count / 3;
    }
}

internal class PlanePrimitive : GeometricPrimitive
{
    public PlanePrimitive(GraphicsDevice graphicsDevice, float width, float depth)
    {
        _graphicsDevice = graphicsDevice;
        
        float w = width / 2;
        float d = depth / 2;
        
        VertexPositionNormalTexture[] vertices = new VertexPositionNormalTexture[4];
        vertices[0] = new VertexPositionNormalTexture(new Vector3(-w, 0, -d), Vector3.Up, new Vector2(0, 0));
        vertices[1] = new VertexPositionNormalTexture(new Vector3(w, 0, -d), Vector3.Up, new Vector2(1, 0));
        vertices[2] = new VertexPositionNormalTexture(new Vector3(-w, 0, d), Vector3.Up, new Vector2(0, 1));
        vertices[3] = new VertexPositionNormalTexture(new Vector3(w, 0, d), Vector3.Up, new Vector2(1, 1));
        
        ushort[] indices = new ushort[] { 0, 1, 2, 1, 3, 2 };
        
        _vertexBuffer = new VertexBuffer(graphicsDevice, typeof(VertexPositionNormalTexture), vertices.Length, BufferUsage.WriteOnly);
        _vertexBuffer.SetData(vertices);
        
        _indexBuffer = new IndexBuffer(graphicsDevice, IndexElementSize.SixteenBits, indices.Length, BufferUsage.WriteOnly);
        _indexBuffer.SetData(indices);
        
        _primitiveCount = indices.Length / 3;
    }
}
