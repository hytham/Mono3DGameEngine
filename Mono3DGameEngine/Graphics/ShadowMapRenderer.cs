using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Mono3DGameEngine.Scene;

namespace Mono3DGameEngine.Graphics;

internal interface IShadowCaster
{
    void DrawShadow(Effect effect, Matrix lightViewProjection);
}

/// <summary>
/// Renders a single camera-centered directional shadow map for the built-in forward effect.
/// </summary>
public static class ShadowMapRenderer
{
    public const int MapSize = 1024;
    private const float ShadowExtent = 80f;
    private const float ShadowDistance = 150f;
    private static RenderTarget2D _shadowMap;

    public static Texture2D CurrentMap { get; private set; }
    public static Matrix LightViewProjection { get; private set; } = Matrix.Identity;
    public static bool IsAvailable => CurrentMap != null;

    public static void Render(Scene.Scene scene, GraphicsDevice device, Effect effect)
    {
        CurrentMap = null;
        if (scene == null || device == null || effect == null || Camera.Main == null)
            return;

        DirectionalLight light = FindShadowLight(scene);
        if (light == null)
            return;

        EnsureTarget(device);
        Vector3 direction = Vector3.Normalize(light.Direction);
        Vector3 center = Camera.Main.Transform.Position;
        Vector3 lightPosition = center - direction * ShadowDistance;
        Vector3 up = Math.Abs(Vector3.Dot(direction, Vector3.Up)) > 0.98f ? Vector3.Right : Vector3.Up;
        Matrix lightView = Matrix.CreateLookAt(lightPosition, center, up);
        Matrix lightProjection = Matrix.CreateOrthographic(ShadowExtent, ShadowExtent, 0.1f, ShadowDistance * 2f);
        Matrix lightViewProjection = lightView * lightProjection;

        RenderTargetBinding[] previousTargets = device.GetRenderTargets();
        Viewport previousViewport = device.Viewport;
        BlendState previousBlend = device.BlendState;
        DepthStencilState previousDepth = device.DepthStencilState;
        RasterizerState previousRasterizer = device.RasterizerState;
        EffectTechnique previousTechnique = effect.CurrentTechnique;
        bool rendered = false;

        try
        {
            device.SetRenderTarget(_shadowMap);
            device.Clear(Color.White);
            device.BlendState = BlendState.Opaque;
            device.DepthStencilState = DepthStencilState.Default;
            device.RasterizerState = RasterizerState.CullCounterClockwise;
            effect.CurrentTechnique = effect.Techniques["ShadowDepth"];
            Shader.SetEffectParameter(effect, "ShadowViewProjection", lightViewProjection);

            foreach (GameObject gameObject in scene.GameObjects.ToArray())
            {
                if (gameObject.Scene != scene || !gameObject.IsActive || gameObject.IsDestroyed)
                    continue;

                foreach (Component component in gameObject.GetComponents<Component>())
                {
                    if (component.IsEnabled && component is IShadowCaster shadowCaster)
                        shadowCaster.DrawShadow(effect, lightViewProjection);
                }
            }

            rendered = true;
        }
        finally
        {
            if (previousTargets.Length == 0)
                device.SetRenderTarget(null);
            else
                device.SetRenderTargets(previousTargets);
            device.Viewport = previousViewport;
            device.BlendState = previousBlend;
            device.DepthStencilState = previousDepth;
            device.RasterizerState = previousRasterizer;
            effect.CurrentTechnique = previousTechnique;
        }

        if (rendered)
        {
            CurrentMap = _shadowMap;
            LightViewProjection = lightViewProjection;
        }
    }

    public static void Apply(Effect effect, bool receiveShadows = true)
    {
        if (effect == null)
            throw new ArgumentNullException(nameof(effect));

        Shader.SetEffectTextureParameter(effect, "ShadowMap", CurrentMap);
        Shader.SetEffectParameter(effect, "ShadowViewProjection", LightViewProjection);
        Shader.SetEffectParameter(effect, "HasShadowMap", receiveShadows && CurrentMap != null);
        Shader.SetEffectParameter(effect, "ShadowBias", 0.0015f);
    }

    public static void Dispose()
    {
        CurrentMap = null;
        _shadowMap?.Dispose();
        _shadowMap = null;
        LightViewProjection = Matrix.Identity;
    }

    private static DirectionalLight FindShadowLight(Scene.Scene scene)
    {
        int acceptedDirectionalLights = 0;
        foreach (GameObject gameObject in scene.GameObjects)
        {
            if (gameObject.Scene != scene || !gameObject.IsActive || gameObject.IsDestroyed)
                continue;

            foreach (DirectionalLight light in gameObject.GetComponents<DirectionalLight>())
            {
                Vector3 direction = light.Direction;
                if (!light.IsEnabled || !float.IsFinite(light.Intensity) || light.Intensity <= 0f ||
                    !float.IsFinite(direction.X) || !float.IsFinite(direction.Y) || !float.IsFinite(direction.Z) ||
                    direction.LengthSquared() <= float.Epsilon)
                    continue;

                if (acceptedDirectionalLights >= 3)
                    return null;

                acceptedDirectionalLights++;
                if (light.CastShadows)
                    return light;
            }
        }

        return null;
    }

    private static void EnsureTarget(GraphicsDevice device)
    {
        if (_shadowMap != null && ReferenceEquals(_shadowMap.GraphicsDevice, device))
            return;

        _shadowMap?.Dispose();
        _shadowMap = new RenderTarget2D(
            device,
            MapSize,
            MapSize,
            false,
            SurfaceFormat.Color,
            DepthFormat.Depth24,
            0,
            RenderTargetUsage.DiscardContents);
    }
}
