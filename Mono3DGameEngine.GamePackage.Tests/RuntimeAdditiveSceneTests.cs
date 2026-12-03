using Microsoft.Xna.Framework;
using Mono3DGameEngine.Scene;
using Xunit;

namespace Mono3DGameEngine.GamePackage.Tests;

public class RuntimeAdditiveSceneTests
{
    private sealed class CountingScene : Mono3DGameEngine.Scene.Scene
    {
        public int EnterCount { get; private set; }
        public int ExitCount { get; private set; }
        public int UpdateCount { get; private set; }
        public int DrawCount { get; private set; }

        public override void OnEnter() => EnterCount++;
        public override void OnExit() => ExitCount++;
        public override void Update(GameTime gameTime) => UpdateCount++;
        public override void Draw(GameTime gameTime) => DrawCount++;
    }

    [Fact]
    public void AdditiveScenesUpdateAndUnloadIdempotently()
    {
        var manager = new SceneManager();
        var primary = new CountingScene();
        var additive = new CountingScene();
        manager.RegisterScene("primary", primary);
        manager.RegisterScene("additive", additive);
        manager.LoadScene("primary");
        manager.Update(new GameTime());

        manager.LoadAdditiveScene("additive");
        manager.LoadAdditiveScene("additive");
        Assert.Equal(1, additive.EnterCount);
        Assert.Contains(additive, manager.AdditiveScenes);

        manager.Update(new GameTime());
        manager.Draw(new GameTime());
        Assert.Equal(2, primary.UpdateCount);
        Assert.Equal(1, additive.UpdateCount);
        Assert.Equal(1, additive.DrawCount);

        manager.UnloadAdditiveScene("additive");
        manager.UnloadAdditiveScene("additive");
        Assert.Equal(1, additive.ExitCount);
        Assert.DoesNotContain(additive, manager.AdditiveScenes);
    }

    [Fact]
    public void AdditiveSceneRejectsPrimaryAndMissingNames()
    {
        var manager = new SceneManager();
        var primary = new CountingScene();
        manager.RegisterScene("primary", primary);
        manager.LoadScene("primary");
        manager.Update(new GameTime());

        Assert.Throws<InvalidOperationException>(() => manager.LoadAdditiveScene("primary"));
        Assert.Throws<ArgumentException>(() => manager.LoadAdditiveScene("missing"));
        Assert.Throws<ArgumentException>(() => manager.UnloadAdditiveScene("missing"));
    }
}
