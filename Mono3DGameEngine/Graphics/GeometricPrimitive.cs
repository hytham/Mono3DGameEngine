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
        return new CubePrimitive(graphicsDevice, size);
    }
    
    public static GeometricPrimitive CreateSphere(GraphicsDevice graphicsDevice, float radius = 1.0f, int tessellation = 16)
    {
        return new SpherePrimitive(graphicsDevice, radius, tessellation);
    }
    
    public static GeometricPrimitive CreateCylinder(GraphicsDevice graphicsDevice, float height = 2.0f, float radius = 1.0f, int tessellation = 32)
    {
        return new CylinderPrimitive(graphicsDevice, height, radius, tessellation);
    }
    
    public static GeometricPrimitive CreateCone(GraphicsDevice graphicsDevice, float height = 2.0f, float radius = 1.0f, int tessellation = 32)
    {
        return new ConePrimitive(graphicsDevice, height, radius, tessellation);
    }
    
    public static GeometricPrimitive CreatePlane(GraphicsDevice graphicsDevice, float width = 10.0f, float depth = 10.0f)
    {
        return new PlanePrimitive(graphicsDevice, width, depth);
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

// Simplified Cylinder, Cone, and Plane for brevity
internal class CylinderPrimitive : GeometricPrimitive
{
    public CylinderPrimitive(GraphicsDevice graphicsDevice, float height, float radius, int tessellation)
    {
        _graphicsDevice = graphicsDevice;
        _vertexBuffer = new VertexBuffer(graphicsDevice, typeof(VertexPositionNormalTexture), 6, BufferUsage.WriteOnly);
        _indexBuffer = new IndexBuffer(graphicsDevice, IndexElementSize.SixteenBits, 6, BufferUsage.WriteOnly);
        _primitiveCount = 2;
    }
}

internal class ConePrimitive : GeometricPrimitive
{
    public ConePrimitive(GraphicsDevice graphicsDevice, float height, float radius, int tessellation)
    {
        _graphicsDevice = graphicsDevice;
        _vertexBuffer = new VertexBuffer(graphicsDevice, typeof(VertexPositionNormalTexture), 6, BufferUsage.WriteOnly);
        _indexBuffer = new IndexBuffer(graphicsDevice, IndexElementSize.SixteenBits, 6, BufferUsage.WriteOnly);
        _primitiveCount = 2;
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
