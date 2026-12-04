using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Mono3DGameEngine.Scene;
using EffectDirectionalLight = Microsoft.Xna.Framework.Graphics.DirectionalLight;
using EngineDirectionalLight = Mono3DGameEngine.Graphics.DirectionalLight;

namespace Mono3DGameEngine.Graphics;

internal sealed class SceneLightingSnapshot
{
    public bool UseDefaultLighting { get; init; }
    public Vector3 AmbientColor { get; init; }
    public Vector3 AmbientLinearColor { get; init; }
    public EngineDirectionalLight[] DirectionalLights { get; init; } = Array.Empty<EngineDirectionalLight>();
    public Vector4[] DirectionalDirections { get; init; } = new Vector4[3];
    public Vector4[] DirectionalColors { get; init; } = new Vector4[3];
    public int DirectionalLightCount { get; init; }
    public Vector4[] PointPositionRanges { get; init; } = new Vector4[4];
    public Vector4[] PointColors { get; init; } = new Vector4[4];
    public float[] PointAttenuations { get; init; } = new float[4];
    public int PointLightCount { get; init; }
    public Vector4[] SpotPositionRanges { get; init; } = new Vector4[4];
    public Vector4[] SpotDirections { get; init; } = new Vector4[4];
    public Vector4[] SpotColors { get; init; } = new Vector4[4];
    public float[] SpotAttenuations { get; init; } = new float[4];
    public int SpotLightCount { get; init; }
}

/// <summary>
/// Applies scene ambient and directional lights to MonoGame's forward BasicEffect.
/// </summary>
internal static class SceneLighting
{
    public static SceneLightingSnapshot Capture(Scene.Scene scene)
    {
        if (scene == null)
            return new SceneLightingSnapshot { UseDefaultLighting = true, AmbientLinearColor = new Vector3(0.08f) };

        Vector3 ambient = Vector3.Zero;
        Vector3 ambientLinear = Vector3.Zero;
        bool hasAmbientLight = false;
        var directionalLights = new List<EngineDirectionalLight>(3);
        var pointLights = new List<PointLight>(4);
        var spotLights = new List<SpotLight>(4);

        foreach (GameObject gameObject in scene.GameObjects)
        {
            if (!gameObject.IsActive || gameObject.IsDestroyed || !ReferenceEquals(gameObject.Scene, scene))
                continue;

            foreach (AmbientLight light in gameObject.GetComponents<AmbientLight>())
            {
                if (!light.IsEnabled || !IsUsableIntensity(light.Intensity))
                    continue;

                ambient += light.Color.ToVector3() * light.Intensity;
                ambientLinear += ToLinear(light.Color) * light.Intensity;
                hasAmbientLight = true;
            }

            foreach (EngineDirectionalLight light in gameObject.GetComponents<EngineDirectionalLight>())
            {
                if (!light.IsEnabled || !IsUsableIntensity(light.Intensity) || !IsUsableDirection(light.Direction) || directionalLights.Count >= 3)
                    continue;

                if (light.CastShadows && (directionalLights.Count == 0 || !directionalLights[0].CastShadows))
                    directionalLights.Insert(0, light);
                else
                    directionalLights.Add(light);
            }

            foreach (PointLight light in gameObject.GetComponents<PointLight>())
            {
                if (light.IsEnabled && IsUsableIntensity(light.Intensity) && IsUsableRange(light.Range) &&
                    IsUsableAttenuation(light.Attenuation) && pointLights.Count < 4)
                    pointLights.Add(light);
            }

            foreach (SpotLight light in gameObject.GetComponents<SpotLight>())
            {
                if (light.IsEnabled && IsUsableIntensity(light.Intensity) && IsUsableRange(light.Range) &&
                    IsUsableAttenuation(light.Attenuation) && IsUsableDirection(light.Direction) &&
                    float.IsFinite(light.SpotAngle) && light.SpotAngle > 0f && light.SpotAngle < 180f && spotLights.Count < 4)
                    spotLights.Add(light);
            }
        }

        if (directionalLights.Count == 0 && pointLights.Count == 0 && spotLights.Count == 0 && !hasAmbientLight)
            return new SceneLightingSnapshot { UseDefaultLighting = true, AmbientLinearColor = new Vector3(0.08f) };

        var directionalDirections = new Vector4[3];
        var directionalColors = new Vector4[3];
        for (int i = 0; i < directionalLights.Count; i++)
        {
            EngineDirectionalLight light = directionalLights[i];
            Vector3 direction = Vector3.Normalize(light.Direction);
            directionalDirections[i] = new Vector4(direction, 0f);
            directionalColors[i] = new Vector4(ToLinear(light.Color), light.Intensity);
        }

        var pointPositionRanges = new Vector4[4];
        var pointColors = new Vector4[4];
        var pointAttenuations = new float[4];
        for (int i = 0; i < pointLights.Count; i++)
        {
            PointLight light = pointLights[i];
            pointPositionRanges[i] = new Vector4(light.Transform.Position, light.Range);
            pointColors[i] = new Vector4(ToLinear(light.Color), light.Intensity);
            pointAttenuations[i] = light.Attenuation;
        }

        var spotPositionRanges = new Vector4[4];
        var spotDirections = new Vector4[4];
        var spotColors = new Vector4[4];
        var spotAttenuations = new float[4];
        for (int i = 0; i < spotLights.Count; i++)
        {
            SpotLight light = spotLights[i];
            Vector3 direction = Vector3.Normalize(light.Direction);
            spotPositionRanges[i] = new Vector4(light.Transform.Position, light.Range);
            spotDirections[i] = new Vector4(direction, (float)Math.Cos(MathHelper.ToRadians(light.SpotAngle / 2f)));
            spotColors[i] = new Vector4(ToLinear(light.Color), light.Intensity);
            spotAttenuations[i] = light.Attenuation;
        }

        return new SceneLightingSnapshot
        {
            AmbientColor = Vector3.Clamp(ambient, Vector3.Zero, Vector3.One),
            AmbientLinearColor = ambientLinear,
            DirectionalLights = directionalLights.ToArray(),
            DirectionalDirections = directionalDirections,
            DirectionalColors = directionalColors,
            DirectionalLightCount = directionalLights.Count,
            PointPositionRanges = pointPositionRanges,
            PointColors = pointColors,
            PointAttenuations = pointAttenuations,
            PointLightCount = pointLights.Count,
            SpotPositionRanges = spotPositionRanges,
            SpotDirections = spotDirections,
            SpotColors = spotColors,
            SpotAttenuations = spotAttenuations,
            SpotLightCount = spotLights.Count
        };
    }

    public static void Apply(BasicEffect effect, SceneLightingSnapshot lighting)
    {
        if (effect == null)
            throw new ArgumentNullException(nameof(effect));
        if (lighting == null)
            throw new ArgumentNullException(nameof(lighting));

        effect.EnableDefaultLighting();
        if (lighting.UseDefaultLighting)
            return;

        effect.LightingEnabled = true;
        effect.AmbientLightColor = lighting.AmbientColor;
        SetDirectionalLight(effect.DirectionalLight0, GetLight(lighting.DirectionalLights, 0));
        SetDirectionalLight(effect.DirectionalLight1, GetLight(lighting.DirectionalLights, 1));
        SetDirectionalLight(effect.DirectionalLight2, GetLight(lighting.DirectionalLights, 2));
    }

    public static void ApplyForwardEffect(Effect effect, SceneLightingSnapshot lighting)
    {
        if (effect == null)
            throw new ArgumentNullException(nameof(effect));
        if (lighting == null)
            throw new ArgumentNullException(nameof(lighting));

        Shader.SetEffectParameter(effect, "AmbientColor", lighting.AmbientLinearColor);
        Shader.SetEffectParameter(effect, "DirectionalLightCount", lighting.DirectionalLightCount);
        Shader.SetEffectParameter(effect, "DirectionalDirections", lighting.DirectionalDirections);
        Shader.SetEffectParameter(effect, "DirectionalColors", lighting.DirectionalColors);
        Shader.SetEffectParameter(effect, "PointLightCount", lighting.PointLightCount);
        Shader.SetEffectParameter(effect, "PointPositionRanges", lighting.PointPositionRanges);
        Shader.SetEffectParameter(effect, "PointColorIntensities", lighting.PointColors);
        Shader.SetEffectParameter(effect, "PointAttenuations", lighting.PointAttenuations);
        Shader.SetEffectParameter(effect, "SpotLightCount", lighting.SpotLightCount);
        Shader.SetEffectParameter(effect, "SpotPositionRanges", lighting.SpotPositionRanges);
        Shader.SetEffectParameter(effect, "SpotDirectionOuterCos", lighting.SpotDirections);
        Shader.SetEffectParameter(effect, "SpotColorIntensities", lighting.SpotColors);
        Shader.SetEffectParameter(effect, "SpotAttenuations", lighting.SpotAttenuations);
    }

    private static EngineDirectionalLight GetLight(EngineDirectionalLight[] lights, int index) =>
        index < lights.Length ? lights[index] : null;

    private static Vector3 ToLinear(Color color)
    {
        Vector3 srgb = color.ToVector3();
        return new Vector3(ToLinear(srgb.X), ToLinear(srgb.Y), ToLinear(srgb.Z));
    }

    private static float ToLinear(float channel) =>
        channel <= 0.04045f ? channel / 12.92f : (float)Math.Pow((channel + 0.055f) / 1.055f, 2.4f);

    private static bool IsUsableDirection(Vector3 direction) =>
        float.IsFinite(direction.X) && float.IsFinite(direction.Y) && float.IsFinite(direction.Z) &&
        direction.LengthSquared() > float.Epsilon;

    private static bool IsUsableRange(float range) => float.IsFinite(range) && range > 0f;
    private static bool IsUsableAttenuation(float attenuation) => float.IsFinite(attenuation) && attenuation >= 0f;

    private static void SetDirectionalLight(EffectDirectionalLight target, EngineDirectionalLight source)
    {
        if (source == null)
        {
            target.Enabled = false;
            return;
        }

        Vector3 direction = source.Direction;
        if (direction.LengthSquared() <= float.Epsilon)
        {
            target.Enabled = false;
            return;
        }

        direction.Normalize();
        Vector3 color = source.Color.ToVector3() * source.Intensity;
        target.Direction = direction;
        target.DiffuseColor = color;
        target.SpecularColor = color;
        target.Enabled = true;
    }

    private static bool IsUsableIntensity(float intensity) =>
        float.IsFinite(intensity) && intensity > 0f;
}
