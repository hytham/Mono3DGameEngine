using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Mono3DGameEngine.Graphics;

/// <summary>
/// Renders 3D meshes with material support
/// </summary>
public class MeshRenderer : Scene.Component, Scene.IRenderQueueComponent, IShadowCaster
{
    public Model Model { get; set; }
    public Material Material { get; set; }
    public Effect Effect { get; set; }
    public Color Color { get; set; } = Color.White;
    public bool CastShadows { get; set; } = true;
    public bool ReceiveShadows { get; set; } = true;
    public int LastFrameDrawCalls { get; private set; }
    public int LastFrameCulledMeshes { get; private set; }
    public bool IsTransparent => Material != null && (Material.IsTransparent || Material.Alpha < 1f);
    public Vector3 RenderSortPosition => Transform.Position;

    private GraphicsDevice _graphicsDevice;
    private RasterizerState _doubleSidedRasterizer;

    public override void Initialize()
    {
        EnsureGraphicsDevice();

        // Create default material if none provided
        if (Material == null)
        {
            Material = MaterialPresets.CreateDefault();
        }
    }
    
    public override void Draw(GameTime gameTime)
    {
        LastFrameDrawCalls = 0;
        LastFrameCulledMeshes = 0;
        EnsureGraphicsDevice();
        if (Model == null || _graphicsDevice == null)
            return;

        Matrix world = Transform.WorldMatrix;
        Camera camera = Camera.Main;
        
        if (camera == null)
            return;
        
        Matrix view = camera.ViewMatrix;
        Matrix projection = camera.ProjectionMatrix;
        BoundingFrustum frustum = camera.ViewFrustum;
        Matrix[] boneTransforms = new Matrix[Model.Bones.Count];
        Model.CopyAbsoluteBoneTransformsTo(boneTransforms);
        SceneLightingSnapshot lighting = SceneLighting.Capture(GameObject.Scene);
        bool transparent = Material != null && (Material.IsTransparent || Material.Alpha < 1f);
        RasterizerState previousRasterizer = _graphicsDevice.RasterizerState;
        BlendState previousBlend = _graphicsDevice.BlendState;
        DepthStencilState previousDepth = _graphicsDevice.DepthStencilState;

        try
        {
            if (Material != null && Material.DoubleSided && _doubleSidedRasterizer != null)
                _graphicsDevice.RasterizerState = _doubleSidedRasterizer;
            if (transparent)
            {
                _graphicsDevice.BlendState = BlendState.AlphaBlend;
                _graphicsDevice.DepthStencilState = DepthStencilState.DepthRead;
            }

            Effect selectedEffect = Effect ?? Material?.Shader?.Effect;
            foreach (ModelMesh mesh in Model.Meshes)
            {
                Matrix meshWorld = boneTransforms[mesh.ParentBone.Index] * world;
                if (!RenderCulling.IsVisible(mesh.BoundingSphere, meshWorld, frustum))
                {
                    LastFrameCulledMeshes++;
                    continue;
                }

                Effect[] originalEffects = null;
                try
                {
                    if (selectedEffect != null)
                    {
                        originalEffects = new Effect[mesh.MeshParts.Count];
                        for (int i = 0; i < mesh.MeshParts.Count; i++)
                        {
                            ModelMeshPart meshPart = mesh.MeshParts[i];
                            originalEffects[i] = meshPart.Effect;
                            meshPart.Effect = selectedEffect;
                        }
                        ConfigureEffect(selectedEffect, meshWorld, view, projection, camera.Transform.Position, lighting);
                    }
                    else
                    {
                        foreach (Effect meshEffect in mesh.Effects)
                            ConfigureEffect(meshEffect, meshWorld, view, projection, camera.Transform.Position, lighting);
                    }

                    int meshDrawCalls = 0;
                    foreach (ModelMeshPart meshPart in mesh.MeshParts)
                        meshDrawCalls += meshPart.Effect.CurrentTechnique.Passes.Count;

                    mesh.Draw();
                    LastFrameDrawCalls += meshDrawCalls;
                }
                finally
                {
                    if (originalEffects != null)
                    {
                        for (int i = 0; i < originalEffects.Length; i++)
                            mesh.MeshParts[i].Effect = originalEffects[i];
                    }
                }
            }
        }
        finally
        {
            _graphicsDevice.RasterizerState = previousRasterizer;
            if (transparent)
            {
                _graphicsDevice.BlendState = previousBlend;
                _graphicsDevice.DepthStencilState = previousDepth;
            }
        }
    }

    internal static Matrix GetNormalTransform(Matrix world)
    {
        float determinant = world.Determinant();
        if (!float.IsFinite(determinant) || Math.Abs(determinant) <= 1e-8f)
            return Matrix.Identity;

        return Matrix.Transpose(Matrix.Invert(world));
    }

    private void EnsureGraphicsDevice()
    {
        if (_graphicsDevice != null || EngineServices.GraphicsDevice == null)
            return;

        _graphicsDevice = EngineServices.GraphicsDevice;
        _doubleSidedRasterizer = new RasterizerState { CullMode = CullMode.None };
    }

    private void ConfigureEffect(Effect effect, Matrix world, Matrix view, Matrix projection, Vector3 cameraPosition, SceneLightingSnapshot lighting)
    {
        if (effect is BasicEffect basicEffect)
        {
            basicEffect.World = world;
            basicEffect.View = view;
            basicEffect.Projection = projection;
            if (Material != null)
                Material.ApplyToEffect(basicEffect);
            else
                basicEffect.DiffuseColor = Color.ToVector3();
            SceneLighting.Apply(basicEffect, lighting);
            basicEffect.PreferPerPixelLighting = true;
            return;
        }

        Shader.SetEffectParameter(effect, "World", world);
        Shader.SetEffectParameter(effect, "WorldInverseTranspose", GetNormalTransform(world));
        Shader.SetEffectParameter(effect, "View", view);
        Shader.SetEffectParameter(effect, "Projection", projection);
        Shader.SetEffectParameter(effect, "CameraPosition", cameraPosition);
        if (Material != null)
            Material.ApplyToEffect(effect);
        else
            Shader.SetEffectParameter(effect, "DiffuseColor", Color.ToVector3());
        SceneLighting.ApplyForwardEffect(effect, lighting);
        ShadowMapRenderer.Apply(effect, ReceiveShadows);
    }

    public void DrawShadow(Effect effect, Matrix lightViewProjection)
    {
        if (!CastShadows || Model == null || effect == null)
            return;

        Matrix[] boneTransforms = new Matrix[Model.Bones.Count];
        Model.CopyAbsoluteBoneTransformsTo(boneTransforms);
        foreach (ModelMesh mesh in Model.Meshes)
        {
            Shader.SetEffectParameter(effect, "World", boneTransforms[mesh.ParentBone.Index] * Transform.WorldMatrix);
            Shader.SetEffectParameter(effect, "ShadowViewProjection", lightViewProjection);
            var originalEffects = new Effect[mesh.MeshParts.Count];
            try
            {
                for (int i = 0; i < mesh.MeshParts.Count; i++)
                {
                    originalEffects[i] = mesh.MeshParts[i].Effect;
                    mesh.MeshParts[i].Effect = effect;
                }
                mesh.Draw();
            }
            finally
            {
                for (int i = 0; i < originalEffects.Length; i++)
                    mesh.MeshParts[i].Effect = originalEffects[i];
            }
        }
    }

    public override void Destroy()
    {
        _doubleSidedRasterizer?.Dispose();
        _doubleSidedRasterizer = null;
    }
}

/// <summary>
/// Renders primitive 3D shapes with material support
/// </summary>
public class PrimitiveRenderer : Scene.Component, Scene.IRenderQueueComponent, IShadowCaster
{
    public enum PrimitiveType
    {
        Cube,
        Sphere,
        Cylinder,
        Cone,
        Plane
    }
    
    private PrimitiveType _type = PrimitiveType.Cube;

    public PrimitiveType Type
    {
        get => _type;
        set
        {
            if (_type == value)
                return;

            _type = value;
            if (_graphicsDevice != null)
            {
                _primitive?.Dispose();
                CreatePrimitive();
            }
        }
    }
    public Material Material { get; set; }
    public Effect Effect { get; set; }
    public Color Color { get; set; } = Color.White;
    public bool Wireframe { get; set; } = false;
    public bool CastShadows { get; set; } = true;
    public bool ReceiveShadows { get; set; } = true;
    public int LastFrameDrawCalls { get; private set; }
    public int LastFrameCulledMeshes { get; private set; }
    public bool IsTransparent => Material != null && (Material.IsTransparent || Material.Alpha < 1f);
    public Vector3 RenderSortPosition => Transform.Position;

    private GraphicsDevice _graphicsDevice;
    private BasicEffect _effect;
    private GeometricPrimitive _primitive;
    private RasterizerState _wireframeRasterizer;
    private RasterizerState _doubleSidedRasterizer;
    private RasterizerState _wireframeDoubleSidedRasterizer;

    public override void Initialize()
    {
        EnsureGraphicsResources();

        // Create default material if none provided
        if (Material == null)
        {
            Material = new Material("Primitive Material")
            {
                DiffuseColor = Color
            };
        }
    }
    
    private void EnsureGraphicsResources()
    {
        if (_graphicsDevice != null || EngineServices.GraphicsDevice == null)
            return;

        _graphicsDevice = EngineServices.GraphicsDevice;
        _effect = new BasicEffect(_graphicsDevice) { PreferPerPixelLighting = true };
        _wireframeRasterizer = new RasterizerState { FillMode = FillMode.WireFrame };
        _doubleSidedRasterizer = new RasterizerState { CullMode = CullMode.None };
        _wireframeDoubleSidedRasterizer = new RasterizerState
        {
            FillMode = FillMode.WireFrame,
            CullMode = CullMode.None
        };
        CreatePrimitive();
    }

    private void CreatePrimitive()
    {
        switch (Type)
        {
            case PrimitiveType.Cube:
                _primitive = GeometricPrimitive.CreateCube(_graphicsDevice);
                break;
            case PrimitiveType.Sphere:
                _primitive = GeometricPrimitive.CreateSphere(_graphicsDevice);
                break;
            case PrimitiveType.Cylinder:
                _primitive = GeometricPrimitive.CreateCylinder(_graphicsDevice);
                break;
            case PrimitiveType.Cone:
                _primitive = GeometricPrimitive.CreateCone(_graphicsDevice);
                break;
            case PrimitiveType.Plane:
                _primitive = GeometricPrimitive.CreatePlane(_graphicsDevice);
                break;
        }
    }
    
    public override void Draw(GameTime gameTime)
    {
        LastFrameDrawCalls = 0;
        LastFrameCulledMeshes = 0;
        EnsureGraphicsResources();
        Effect activeEffect = Effect ?? Material?.Shader?.Effect ?? _effect;
        if (_primitive == null || activeEffect == null)
            return;

        Camera camera = Camera.Main;
        if (camera == null)
            return;
        
        Matrix world = Transform.WorldMatrix;
        if (!RenderCulling.IsVisible(GetLocalBounds(), world, camera.ViewFrustum))
        {
            LastFrameCulledMeshes = 1;
            return;
        }

        if (activeEffect is BasicEffect basicEffect)
        {
            basicEffect.World = world;
            basicEffect.View = camera.ViewMatrix;
            basicEffect.Projection = camera.ProjectionMatrix;
            SceneLighting.Apply(basicEffect, SceneLighting.Capture(GameObject.Scene));
            if (Material != null)
                Material.ApplyToEffect(basicEffect);
            else
                basicEffect.DiffuseColor = Color.ToVector3();
        }
        else
        {
            Shader.SetEffectParameter(activeEffect, "World", world);
            Shader.SetEffectParameter(activeEffect, "WorldInverseTranspose", MeshRenderer.GetNormalTransform(world));
            Shader.SetEffectParameter(activeEffect, "View", camera.ViewMatrix);
            Shader.SetEffectParameter(activeEffect, "Projection", camera.ProjectionMatrix);
            Shader.SetEffectParameter(activeEffect, "CameraPosition", camera.Transform.Position);
            if (Material != null)
                Material.ApplyToEffect(activeEffect);
            else
                Shader.SetEffectParameter(activeEffect, "DiffuseColor", Color.ToVector3());
            SceneLighting.ApplyForwardEffect(activeEffect, SceneLighting.Capture(GameObject.Scene));
            ShadowMapRenderer.Apply(activeEffect, ReceiveShadows);
        }

        bool transparent = Material != null && (Material.IsTransparent || Material.Alpha < 1f);
        RasterizerState previousRasterizer = _graphicsDevice.RasterizerState;
        BlendState previousBlend = _graphicsDevice.BlendState;
        DepthStencilState previousDepth = _graphicsDevice.DepthStencilState;
        bool doubleSided = Material != null && Material.DoubleSided;

        try
        {
            if (Wireframe && doubleSided)
                _graphicsDevice.RasterizerState = _wireframeDoubleSidedRasterizer;
            else if (Wireframe)
                _graphicsDevice.RasterizerState = _wireframeRasterizer;
            else if (doubleSided)
                _graphicsDevice.RasterizerState = _doubleSidedRasterizer;

            if (transparent)
            {
                _graphicsDevice.BlendState = BlendState.AlphaBlend;
                _graphicsDevice.DepthStencilState = DepthStencilState.DepthRead;
            }

            _primitive.Draw(activeEffect);
            LastFrameDrawCalls = activeEffect.CurrentTechnique.Passes.Count;
        }
        finally
        {
            _graphicsDevice.RasterizerState = previousRasterizer;
            if (transparent)
            {
                _graphicsDevice.BlendState = previousBlend;
                _graphicsDevice.DepthStencilState = previousDepth;
            }
        }
    }

    public void DrawShadow(Effect effect, Matrix lightViewProjection)
    {
        if (!CastShadows || _primitive == null || effect == null)
            return;

        Shader.SetEffectParameter(effect, "World", Transform.WorldMatrix);
        Shader.SetEffectParameter(effect, "ShadowViewProjection", lightViewProjection);
        _primitive.Draw(effect);
    }

    private BoundingSphere GetLocalBounds()
    {
        float radius = Type switch
        {
            PrimitiveType.Cube => (float)Math.Sqrt(3f) / 2f,
            PrimitiveType.Sphere => 1f,
            PrimitiveType.Cylinder => (float)Math.Sqrt(2f),
            PrimitiveType.Cone => (float)Math.Sqrt(2f),
            PrimitiveType.Plane => (float)Math.Sqrt(50f),
            _ => throw new System.InvalidOperationException($"Unsupported primitive type: {Type}.")
        };

        return new BoundingSphere(Vector3.Zero, radius);
    }

    public override void Destroy()
    {
        _primitive?.Dispose();
        _effect?.Dispose();
        _wireframeRasterizer?.Dispose();
        _doubleSidedRasterizer?.Dispose();
        _wireframeDoubleSidedRasterizer?.Dispose();
        _graphicsDevice = null;
    }
}
