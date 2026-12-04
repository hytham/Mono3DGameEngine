using Microsoft.Xna.Framework;
using Mono3DGameEngine.Graphics;
using Mono3DGameEngine.Scene;
using Xunit;

namespace Mono3DGameEngine.GamePackage.Tests;

[CollectionDefinition("Camera rendering", DisableParallelization = true)]
public sealed class CameraRenderingTestCollection
{
}

[Collection("Camera rendering")]
public class RuntimeCameraRenderingTests
{
    [Fact]
    public void CameraProjectionUsesCurrentSettings()
    {
        var camera = new Camera();
        Matrix original = camera.ProjectionMatrix;

        camera.FieldOfView = MathHelper.Pi / 3f;
        Matrix widerFieldOfView = camera.ProjectionMatrix;
        camera.NearPlane = 0.5f;
        Matrix changedNearPlane = camera.ProjectionMatrix;
        camera.FarPlane = 250f;
        Matrix changedFarPlane = camera.ProjectionMatrix;

        Assert.NotEqual(original.M11, widerFieldOfView.M11);
        Assert.NotEqual(widerFieldOfView.M33, changedNearPlane.M33);
        Assert.NotEqual(changedNearPlane.M33, changedFarPlane.M33);
    }

    [Fact]
    public void CameraFrustumIsRebuiltWhenProjectionChanges()
    {
        var gameObject = new GameObject("camera");
        Camera camera = gameObject.AddComponent<Camera>();
        try
        {
            var originalFrustum = camera.ViewFrustum;
            camera.FieldOfView = MathHelper.Pi / 3f;

            Assert.NotSame(originalFrustum, camera.ViewFrustum);
        }
        finally
        {
            gameObject.Destroy();
        }
    }

    [Fact]
    public void CameraRejectsInvalidProjectionSettings()
    {
        var camera = new Camera();

        Assert.Throws<ArgumentOutOfRangeException>(() => camera.FieldOfView = 0f);
        Assert.Throws<ArgumentOutOfRangeException>(() => camera.FieldOfView = float.NaN);
        Assert.Throws<ArgumentOutOfRangeException>(() => camera.NearPlane = 0f);
        Assert.Throws<ArgumentOutOfRangeException>(() => camera.NearPlane = camera.FarPlane);
        Assert.Throws<ArgumentOutOfRangeException>(() => camera.FarPlane = camera.NearPlane);
        Assert.Throws<ArgumentOutOfRangeException>(() => camera.FarPlane = float.PositiveInfinity);
    }
}
