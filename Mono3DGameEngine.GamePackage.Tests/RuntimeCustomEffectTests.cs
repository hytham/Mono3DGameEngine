using Mono3DGameEngine.Graphics;
using Xunit;

namespace Mono3DGameEngine.GamePackage.Tests;

public class RuntimeCustomEffectTests
{
    [Fact]
    public void ShaderCachesParametersUntilAnEffectCanBeApplied()
    {
        var shader = new Shader(null!);

        shader.SetParameter("Roughness", 0.25f);

        Assert.Equal(0.25f, shader.GetParameter<float>("Roughness"));
        Assert.Throws<ArgumentException>(() => shader.SetParameter(" ", 1f));
    }

    [Fact]
    public void MaterialClonePreservesShaderInputsAndCustomParameters()
    {
        var shader = new Shader(null!);
        var material = new Material("Custom")
        {
            Shader = shader,
            Metallic = 0.7f,
            Roughness = 0.2f,
            Alpha = 0.8f,
            DoubleSided = true,
            UseNormalMap = true,
            UseSpecularMap = true,
            UseEmissiveMap = true
        };
        material.SetParameter("CustomValue", 3f);
        material.SetParameter("Exposure", 1.25f);

        Material clone = material.Clone();

        Assert.Same(shader, clone.Shader);
        Assert.Equal(0.7f, clone.Metallic);
        Assert.Equal(0.2f, clone.Roughness);
        Assert.Equal(0.8f, clone.Alpha);
        Assert.True(clone.DoubleSided);
        Assert.True(clone.UseNormalMap);
        Assert.True(clone.UseSpecularMap);
        Assert.True(clone.UseEmissiveMap);
        Assert.Equal(3f, clone.GetParameter<float>("CustomValue"));
        Assert.Equal(1.25f, clone.GetParameter<float>("Exposure"));
    }

    [Fact]
    public void ApplyingMaterialRequiresAnEffect()
    {
        Assert.Throws<ArgumentNullException>(() => new Material().ApplyToEffect(null!));
    }
}
