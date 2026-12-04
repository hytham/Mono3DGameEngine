#if OPENGL
#define SV_POSITION POSITION
#endif

float4x4 World;
float4x4 View;
float4x4 Projection;
float4x4 WorldInverseTranspose;
float4 BaseColor = float4(1, 1, 1, 1);
float Metallic = 0;
float Roughness = 0.5;
float Alpha = 1;
float Emission = 0;
float3 EmissiveColor = float3(0, 0, 0);
float2 TextureScale = float2(1, 1);
float2 TextureOffset = float2(0, 0);
float3 AmbientColor = float3(0.08, 0.08, 0.08);
float3 CameraPosition;
float Exposure = 1;
float4x4 ShadowViewProjection;
float ShadowBias = 0.0015;
bool HasShadowMap = false;
bool HasDiffuseTexture = false;
bool HasNormalMap = false;
bool HasSpecularMap = false;
bool HasEmissiveMap = false;
int DirectionalLightCount = 0;
int PointLightCount = 0;
int SpotLightCount = 0;
float4 DirectionalDirections[3];
float4 DirectionalColors[3];
float4 PointPositionRanges[4];
float4 PointColorIntensities[4];
float PointAttenuations[4];
float4 SpotPositionRanges[4];
float4 SpotDirectionOuterCos[4];
float4 SpotColorIntensities[4];
float SpotAttenuations[4];

texture ShadowMap;
texture DiffuseTexture;
texture NormalMap;
texture SpecularMap;
texture EmissiveMap;

sampler ShadowSampler = sampler_state
{
    Texture = <ShadowMap>;
    MinFilter = Point;
    MagFilter = Point;
    MipFilter = None;
    AddressU = Clamp;
    AddressV = Clamp;
};

sampler DiffuseSampler = sampler_state
{
    Texture = <DiffuseTexture>;
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Wrap;
    AddressV = Wrap;
};

sampler NormalSampler = sampler_state
{
    Texture = <NormalMap>;
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Wrap;
    AddressV = Wrap;
};

sampler SpecularSampler = sampler_state
{
    Texture = <SpecularMap>;
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Wrap;
    AddressV = Wrap;
};

sampler EmissiveSampler = sampler_state
{
    Texture = <EmissiveMap>;
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Wrap;
    AddressV = Wrap;
};

struct VertexInput
{
    float4 Position : POSITION0;
    float3 Normal : NORMAL0;
    float2 TexCoord : TEXCOORD0;
};

struct PixelInput
{
    float4 Position : SV_POSITION;
    float3 WorldPosition : TEXCOORD0;
    float3 Normal : TEXCOORD1;
    float2 TexCoord : TEXCOORD2;
};

float3 SrgbToLinear(float3 color)
{
    color = max(color, 0);
    float3 low = color / 12.92;
    float3 high = pow((color + 0.055) / 1.055, 2.4);
    return lerp(low, high, step(0.04045, color));
}

float3 LinearToSrgb(float3 color)
{
    color = max(color, 0);
    float3 low = 12.92 * color;
    float3 high = 1.055 * pow(max(color, 0.0031308), 1.0 / 2.4) - 0.055;
    return lerp(low, high, step(0.0031308, color));
}

float3 AcesToneMap(float3 color)
{
    return saturate((color * (2.51 * color + 0.03)) / (color * (2.43 * color + 0.59) + 0.14));
}

float SampleShadow(float3 worldPosition)
{
    float enabled = HasShadowMap ? 1 : 0;
    float4 shadowPosition = mul(float4(worldPosition, 1), ShadowViewProjection);
    float3 shadowCoord = shadowPosition.xyz / max(shadowPosition.w, 0.0001);
#if OPENGL
    shadowCoord.z = shadowCoord.z * 0.5 + 0.5;
#endif
    float2 shadowUv = float2(shadowCoord.x * 0.5 + 0.5, -shadowCoord.y * 0.5 + 0.5);
    float inside = step(0, shadowUv.x) * step(shadowUv.x, 1) * step(0, shadowUv.y) * step(shadowUv.y, 1) * step(0, shadowCoord.z) * step(shadowCoord.z, 1);
    float storedDepth = tex2D(ShadowSampler, shadowUv).r;
    float visibility = step(shadowCoord.z - ShadowBias, storedDepth);
    return lerp(1, visibility, enabled * inside);
}

PixelInput VSMain(VertexInput input)
{
    PixelInput output;
    float4 worldPosition = mul(input.Position, World);
    output.Position = mul(mul(worldPosition, View), Projection);
    output.WorldPosition = worldPosition.xyz;
    output.Normal = normalize(mul(input.Normal, (float3x3)WorldInverseTranspose));
    output.TexCoord = input.TexCoord * TextureScale + TextureOffset;
    return output;
}

float3 FresnelSchlick(float cosine, float3 f0)
{
    return f0 + (1 - f0) * pow(1 - saturate(cosine), 5);
}

float DistributionGgx(float nDotH, float roughness)
{
    float a = roughness * roughness;
    float a2 = a * a;
    float denominator = nDotH * nDotH * (a2 - 1) + 1;
    return a2 / max(3.14159265 * denominator * denominator, 0.0001);
}

float GeometrySchlick(float nDotDirection, float roughness)
{
    float k = (roughness + 1) * (roughness + 1) / 8;
    return nDotDirection / max(nDotDirection * (1 - k) + k, 0.0001);
}

float3 EvaluateLight(float3 normal, float3 viewDirection, float3 lightDirection,
    float3 radiance, float3 albedo, float3 specularTint, float metallic, float roughness)
{
    float nDotL = saturate(dot(normal, lightDirection));
    float nDotV = saturate(dot(normal, viewDirection));
    float3 halfDirection = normalize(viewDirection + lightDirection);
    float nDotH = saturate(dot(normal, halfDirection));
    float hDotV = saturate(dot(halfDirection, viewDirection));
    float3 f0 = lerp(float3(0.04, 0.04, 0.04) * specularTint, albedo, metallic);
    float3 fresnel = FresnelSchlick(hDotV, f0);
    float distribution = DistributionGgx(nDotH, roughness);
    float geometry = GeometrySchlick(nDotV, roughness) * GeometrySchlick(nDotL, roughness);
    float3 specular = distribution * geometry * fresnel / max(4 * nDotV * nDotL, 0.001);
    float3 diffuseWeight = (1 - fresnel) * (1 - metallic);
    return (diffuseWeight * albedo / 3.14159265 + specular) * radiance * nDotL;
}

float3 EvaluatePointLight(int index, float3 position, float3 normal, float3 viewDirection,
    float3 albedo, float3 specularTint, float metallic, float roughness)
{
    float3 toLight = PointPositionRanges[index].xyz - position;
    float distanceToLight = length(toLight);
    float range = PointPositionRanges[index].w;
    float active = step(distanceToLight, range) * step(0.0001, distanceToLight);
    float rangeFade = saturate(1 - distanceToLight / max(range, 0.0001));
    rangeFade *= rangeFade;
    float attenuation = active * rangeFade / (1 + PointAttenuations[index] * distanceToLight * distanceToLight);
    float3 radiance = PointColorIntensities[index].rgb * PointColorIntensities[index].w * attenuation;
    return EvaluateLight(normal, viewDirection, toLight / max(distanceToLight, 0.0001), radiance, albedo, specularTint, metallic, roughness);
}

float3 EvaluateSpotLight(int index, float3 position, float3 normal, float3 viewDirection,
    float3 albedo, float3 specularTint, float metallic, float roughness)
{
    float3 toLight = SpotPositionRanges[index].xyz - position;
    float distanceToLight = length(toLight);
    float range = SpotPositionRanges[index].w;
    float active = step(distanceToLight, range) * step(0.0001, distanceToLight);
    float3 lightToSurface = -toLight / max(distanceToLight, 0.0001);
    float cone = saturate((dot(lightToSurface, normalize(SpotDirectionOuterCos[index].xyz)) -
        SpotDirectionOuterCos[index].w) / max(1 - SpotDirectionOuterCos[index].w, 0.0001));
    float rangeFade = saturate(1 - distanceToLight / range);
    rangeFade *= rangeFade;
    float attenuation = active * cone * rangeFade /
        (1 + SpotAttenuations[index] * distanceToLight * distanceToLight);
    float3 radiance = SpotColorIntensities[index].rgb * SpotColorIntensities[index].w * attenuation;
    return EvaluateLight(normal, viewDirection, toLight / max(distanceToLight, 0.0001), radiance, albedo, specularTint, metallic, roughness);
}

float4 PSMain(PixelInput input) : COLOR0
{
    float3 geometricNormal = normalize(input.Normal);
    float3 normal = geometricNormal;
    float hasNormalMap = HasNormalMap ? 1 : 0;
    float3 tangentSample = tex2D(NormalSampler, input.TexCoord).xyz * 2 - 1;
    float3 positionDx = ddx(input.WorldPosition);
    float3 positionDy = ddy(input.WorldPosition);
    float2 texCoordDx = ddx(input.TexCoord);
    float2 texCoordDy = ddy(input.TexCoord);
    float3 tangent = normalize(positionDx * texCoordDy.y - positionDy * texCoordDx.y);
    float3 bitangent = normalize(-positionDx * texCoordDy.x + positionDy * texCoordDx.x);
    float3 mappedNormal = normalize(tangent * tangentSample.x + bitangent * tangentSample.y + geometricNormal * tangentSample.z);
    normal = normalize(lerp(geometricNormal, mappedNormal, hasNormalMap));
    float3 viewDirection = normalize(CameraPosition - input.WorldPosition);
    float4 sampledBase = tex2D(DiffuseSampler, input.TexCoord);
    float hasDiffuseTexture = HasDiffuseTexture ? 1 : 0;
    sampledBase = lerp(float4(1, 1, 1, 1), sampledBase, hasDiffuseTexture);
    float3 albedo = SrgbToLinear(BaseColor.rgb) * SrgbToLinear(sampledBase.rgb);
    float alpha = BaseColor.a * Alpha * sampledBase.a;
    float metallic = saturate(Metallic);
    float roughness = clamp(Roughness, 0.04, 1);
    float hasSpecularMap = HasSpecularMap ? 1 : 0;
    float3 sampledSpecular = lerp(float3(1, 1, 1), tex2D(SpecularSampler, input.TexCoord).rgb, hasSpecularMap);
    float3 color = AmbientColor * albedo * (1 - metallic);

    [unroll]
    for (int directional = 0; directional < 3; directional++)
    {
        float active = step(directional, DirectionalLightCount - 1);
        float3 direction = normalize(DirectionalDirections[directional].xyz);
        float shadowVisibility = SampleShadow(input.WorldPosition);
        float firstLight = step(directional, 0);
        color += active * lerp(1, shadowVisibility, firstLight) * EvaluateLight(normal, viewDirection, -direction,
            DirectionalColors[directional].rgb * DirectionalColors[directional].w,
            albedo, sampledSpecular, metallic, roughness);
    }

    [unroll]
    for (int pointIndex = 0; pointIndex < 4; pointIndex++)
    {
        float active = step(pointIndex, PointLightCount - 1);
        color += active * EvaluatePointLight(pointIndex, input.WorldPosition, normal, viewDirection, albedo, sampledSpecular, metallic, roughness);
    }

    [unroll]
    for (int spotIndex = 0; spotIndex < 4; spotIndex++)
    {
        float active = step(spotIndex, SpotLightCount - 1);
        color += active * EvaluateSpotLight(spotIndex, input.WorldPosition, normal, viewDirection, albedo, sampledSpecular, metallic, roughness);
    }

    float3 emissive = SrgbToLinear(EmissiveColor) * Emission;
    float hasEmissiveMap = HasEmissiveMap ? 1 : 0;
    emissive += hasEmissiveMap * SrgbToLinear(tex2D(EmissiveSampler, input.TexCoord).rgb) * Emission;
    float3 displayColor = AcesToneMap(max(color + emissive, 0) * max(Exposure, 0));
    return float4(LinearToSrgb(displayColor), alpha);
}

struct ShadowPixelInput
{
    float4 Position : SV_POSITION;
};

ShadowPixelInput ShadowVS(VertexInput input)
{
    ShadowPixelInput output;
    output.Position = mul(mul(input.Position, World), ShadowViewProjection);
    return output;
}

float4 ShadowPS(ShadowPixelInput input) : COLOR0
{
    return float4(input.Position.z, input.Position.z, input.Position.z, 1);
}

technique ForwardPbr
{
    pass P0
    {
        VertexShader = compile vs_3_0 VSMain();
        PixelShader = compile ps_3_0 PSMain();
    }
}

technique ShadowDepth
{
    pass P0
    {
        VertexShader = compile vs_3_0 ShadowVS();
        PixelShader = compile ps_3_0 ShadowPS();
    }
}
