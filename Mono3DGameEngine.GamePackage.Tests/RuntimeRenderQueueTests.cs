using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Mono3DGameEngine.Graphics;
using Mono3DGameEngine.Scene;
using Xunit;

namespace Mono3DGameEngine.GamePackage.Tests;

[Collection("Camera rendering")]
public class RuntimeRenderQueueTests
{
    public sealed class RecordingRenderer : Component, IRenderQueueComponent
    {
        public static List<string> DrawOrder { get; } = new();
        public string Id { get; set; } = string.Empty;
        public bool IsTransparent { get; set; }
        public Vector3 RenderSortPosition => Transform.Position;

        public override void Draw(GameTime gameTime) => DrawOrder.Add(Id);
    }

    private sealed class TestScene : Mono3DGameEngine.Scene.Scene
    {
    }

    [Fact]
    public void SceneDrawsOpaqueBeforeTransparentAndSortsTransparentBackToFront()
    {
        RecordingRenderer.DrawOrder.Clear();
        Camera.Main = null;
        var scene = new TestScene();
        var cameraObject = new GameObject("camera");
        cameraObject.AddComponent<Camera>();
        scene.AddGameObject(cameraObject);

        try
        {
            AddRenderer(scene, "near", true, new Vector3(0f, 0f, -2f));
            AddRenderer(scene, "opaque", false, new Vector3(0f, 0f, -1f));
            AddRenderer(scene, "far", true, new Vector3(0f, 0f, -10f));

            scene.Draw(new GameTime());

            Assert.Equal(new[] { "opaque", "far", "near" }, RecordingRenderer.DrawOrder);
        }
        finally
        {
            cameraObject.Destroy();
        }
    }

    [Fact]
    public void SceneUsesInsertionOrderWithoutActiveCamera()
    {
        RecordingRenderer.DrawOrder.Clear();
        Camera.Main = null;
        var scene = new TestScene();
        AddRenderer(scene, "first", true, Vector3.Zero);
        AddRenderer(scene, "second", false, Vector3.Zero);

        scene.Draw(new GameTime());

        Assert.Equal(new[] { "first", "second" }, RecordingRenderer.DrawOrder);
    }

    private static void AddRenderer(TestScene scene, string id, bool transparent, Vector3 position)
    {
        var gameObject = new GameObject(id);
        gameObject.Transform.Position = position;
        RecordingRenderer renderer = gameObject.AddComponent<RecordingRenderer>();
        renderer.Id = id;
        renderer.IsTransparent = transparent;
        scene.AddGameObject(gameObject);
    }
}
