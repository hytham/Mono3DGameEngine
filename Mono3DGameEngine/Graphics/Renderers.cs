using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Mono3DGameEngine.Graphics;

/// <summary>
/// Renders 3D meshes with material support
/// </summary>
public class MeshRenderer : Scene.Component
{
    public Model Model { get; set; }
    public Material Material { get; set; }
    public Effect Effect { get; set; }
    public Color Color { get; set; } = Color.White;
    public bool CastShadows { get; set; } = true;
    public bool ReceiveShadows { get; set; } = true;
    
    private GraphicsDevice _graphicsDevice;
    
    public override void Initialize()
    {
        _graphicsDevice = GameObject.Scene != null ? 
            EngineServices.GraphicsDevice : null;
        
        // Create default material if none provided
        if (Material == null)
        {
            Material = MaterialPresets.CreateDefault();
        }
    }
    
    public override void Draw(GameTime gameTime)
    {
        if (Model == null || _graphicsDevice == null)
            return;
        
        Matrix world = Transform.WorldMatrix;
        Camera camera = Camera.Main;
        
        if (camera == null)
            return;
        
        Matrix view = camera.ViewMatrix;
        Matrix projection = camera.ProjectionMatrix;
        
        foreach (ModelMesh mesh in Model.Meshes)
        {
            foreach (BasicEffect effect in mesh.Effects)
            {
                effect.World = world;
                effect.View = view;
                effect.Projection = projection;
                
                // Apply material if available
                if (Material != null)
                {
                    Material.ApplyToEffect(effect);
                }
                else
                {
                    effect.DiffuseColor = Color.ToVector3();
                }
                
                effect.EnableDefaultLighting();
                effect.PreferPerPixelLighting = true;
            }
            
            mesh.Draw();
        }
    }
}

/// <summary>
/// Renders primitive 3D shapes with material support
/// </summary>
public class PrimitiveRenderer : Scene.Component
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
    public Color Color { get; set; } = Color.White;
    public bool Wireframe { get; set; } = false;
    
    private GraphicsDevice _graphicsDevice;
    private BasicEffect _effect;
    private GeometricPrimitive _primitive;
    
    public override void Initialize()
    {
        _graphicsDevice = EngineServices.GraphicsDevice;
        
        if (_graphicsDevice != null)
        {
            _effect = new BasicEffect(_graphicsDevice);
            _effect.EnableDefaultLighting();
            _effect.PreferPerPixelLighting = true;
            
            CreatePrimitive();
        }
        
        // Create default material if none provided
        if (Material == null)
        {
            Material = new Material("Primitive Material")
            {
                DiffuseColor = Color
            };
        }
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
        if (_primitive == null || _effect == null)
            return;
        
        Camera camera = Camera.Main;
        if (camera == null)
            return;
        
        _effect.World = Transform.WorldMatrix;
        _effect.View = camera.ViewMatrix;
        _effect.Projection = camera.ProjectionMatrix;
        
        // Apply material if available
        if (Material != null)
        {
            Material.ApplyToEffect(_effect);
        }
        else
        {
            _effect.DiffuseColor = Color.ToVector3();
        }
        
        if (Wireframe)
        {
            RasterizerState rasterizerState = new RasterizerState();
            rasterizerState.FillMode = FillMode.WireFrame;
            _graphicsDevice.RasterizerState = rasterizerState;
        }
        
        _primitive.Draw(_effect);
        
        if (Wireframe)
        {
            _graphicsDevice.RasterizerState = RasterizerState.CullCounterClockwise;
        }
    }
    
    public override void Destroy()
    {
        _primitive?.Dispose();
        _effect?.Dispose();
    }
}
