using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Mono3DGameEngine.Graphics;
using Xunit;

namespace Mono3DGameEngine.GamePackage.Tests;

public class RuntimeRenderCullingTests
{
    [Fact]
    public void IsVisibleKeepsIntersectingBoundsAndRejectsOutsideFrustum()
    {
        var frustum = CreateTestFrustum();

        Assert.True(RenderCulling.IsVisible(
            new BoundingSphere(new Vector3(0f, 0f, -5f), 0.5f), Matrix.Identity, frustum));
        Assert.True(RenderCulling.IsVisible(
            new BoundingSphere(new Vector3(0f, 0f, -0.5f), 1f), Matrix.Identity, frustum));
        Assert.False(RenderCulling.IsVisible(
            new BoundingSphere(new Vector3(0f, 0f, 5f), 0.5f), Matrix.Identity, frustum));
        Assert.False(RenderCulling.IsVisible(
            new BoundingSphere(new Vector3(20f, 0f, -5f), 0.5f), Matrix.Identity, frustum));
    }

    [Fact]
    public void TransformBoundsAppliesTranslationAndConservativeNonUniformScale()
    {
        var localBounds = new BoundingSphere(new Vector3(1f, 2f, 3f), 2f);
        Matrix world = Matrix.CreateScale(2f, 3f, 4f) * Matrix.CreateTranslation(5f, 6f, 7f);

        BoundingSphere worldBounds = RenderCulling.TransformBounds(localBounds, world);

        Assert.Equal(new Vector3(7f, 12f, 19f), worldBounds.Center);
        Assert.Equal(8f, worldBounds.Radius, 5);
    }

    [Fact]
    public void TransformBoundsRejectsInvalidRadiusAndVisibilityRequiresFrustum()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => RenderCulling.TransformBounds(
            new BoundingSphere(Vector3.Zero, -1f), Matrix.Identity));
        Assert.Throws<ArgumentOutOfRangeException>(() => RenderCulling.TransformBounds(
            new BoundingSphere(Vector3.Zero, float.NaN), Matrix.Identity));
        Assert.Throws<ArgumentNullException>(() => RenderCulling.IsVisible(
            new BoundingSphere(Vector3.Zero, 1f), Matrix.Identity, null!));
    }

    private static BoundingFrustum CreateTestFrustum()
    {
        Matrix view = Matrix.CreateLookAt(Vector3.Zero, Vector3.Forward, Vector3.Up);
        Matrix projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.PiOver2, 1f, 1f, 10f);
        return new BoundingFrustum(view * projection);
    }
}
