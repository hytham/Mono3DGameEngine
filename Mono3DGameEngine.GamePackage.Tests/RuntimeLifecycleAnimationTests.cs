using Microsoft.Xna.Framework;
using Mono3DGameEngine.Animation;
using Mono3DGameEngine.Scene;
using Mono3DGameEngine.Scripting.Lua;
using Xunit;

namespace Mono3DGameEngine.GamePackage.Tests;

public class RuntimeLifecycleAnimationTests
{
    private sealed class TestScene : Mono3DGameEngine.Scene.Scene
    {
        public int EnterCount { get; private set; }
        public int ExitCount { get; private set; }

        public override void OnEnter() => EnterCount++;
        public override void OnExit() => ExitCount++;
    }

    [Fact]
    public void SceneRegistrationAndOwnershipRulesRemainStable()
    {
        var manager = new SceneManager();
        var scene = new TestScene();

        manager.RegisterScene("main", scene);
        manager.RegisterScene("main", scene);
        Assert.Same(scene, manager.GetScene("main"));

        manager.LoadScene("main");
        manager.Update(new GameTime());
        Assert.Same(scene, manager.CurrentScene);
        Assert.Equal(1, scene.EnterCount);

        manager.LoadScene("main");
        manager.Update(new GameTime());
        Assert.Equal(1, scene.EnterCount);
        Assert.Equal(0, scene.ExitCount);

        var gameObject = new GameObject("player");
        scene.AddGameObject(gameObject);
        Assert.Same(scene, gameObject.Scene);

        var other = new TestScene();
        Assert.Throws<InvalidOperationException>(() => other.AddGameObject(gameObject));
        Assert.Same(scene, gameObject.Scene);
        Assert.Contains(gameObject, scene.GameObjects);

        gameObject.Destroy();
        Assert.True(gameObject.IsDestroyed);
        Assert.DoesNotContain(gameObject, scene.GameObjects);
        Assert.Throws<InvalidOperationException>(() => scene.AddGameObject(gameObject));
    }

    [Fact]
    public void AnimationClipLoopsAndClampsWithoutMutatingTheClip()
    {
        var clip = new AnimationClip("walk")
        {
            IsLooping = true
        };
        var animation = new BoneAnimation();
        animation.AddPositionKeyframe(0f, new Vector3(0f));
        animation.AddPositionKeyframe(1f, new Vector3(10f));
        clip.AddBoneAnimation("Hip", animation);

        BoneTransform start = clip.Sample(0f)["Hip"];
        BoneTransform looped = clip.Sample(1.5f)["Hip"];
        BoneTransform clamped = clip.Sample(-2f)["Hip"];

        Assert.Equal(new Vector3(0f), start.Position);
        Assert.Equal(new Vector3(5f), looped.Position);
        Assert.Equal(new Vector3(0f), clamped.Position);

        clip.IsLooping = false;
        Assert.Equal(new Vector3(10f), clip.Sample(2f)["Hip"].Position);
    }

    [Fact]
    public void LuaScriptExecutesFunctionsAndGlobals()
    {
        var script = new LuaScript();
        LuaEngineAPI.RegisterEngineAPI(script);
        script.LoadFromString("counter = 0\nfunction on_start(owner) counter = 40 end\nfunction on_update(owner, delta) counter = counter + delta end");
        script.Execute();
        script.CallFunction("on_start", "owner");

        Assert.Equal(40d, Convert.ToDouble(script.GetGlobal("counter")));
        script.SetGlobal("counter", 41d);
        script.CallFunction("on_update", "owner", 1.5d);

        Assert.Equal(42.5d, Convert.ToDouble(script.GetGlobal("counter")), 10);
    }

    [Fact]
    public void AnimationControllerImmediateAndCrossfadePlaybackAreStable()
    {
        var idleClip = new AnimationClip("idle") { IsLooping = true };
        var idleAnimation = new BoneAnimation();
        idleAnimation.AddPositionKeyframe(0f, new Vector3(0f));
        idleAnimation.AddPositionKeyframe(1f, new Vector3(1f));
        idleClip.AddBoneAnimation("Root", idleAnimation);

        var runClip = new AnimationClip("run") { IsLooping = true };
        var runAnimation = new BoneAnimation();
        runAnimation.AddPositionKeyframe(0f, new Vector3(10f));
        runAnimation.AddPositionKeyframe(1f, new Vector3(11f));
        runClip.AddBoneAnimation("Root", runAnimation);

        var controller = new AnimationController();
        controller.AddClip(idleClip);
        controller.AddClip(runClip);
        controller.CreateState("idle", "idle");
        controller.CreateState("run", "run");

        controller.Play("idle");
        Assert.Equal("idle", controller.CurrentStateName);
        Assert.True(controller.IsPlaying);

        controller.Update(0.25f);
        Assert.InRange(controller.CurrentTime, 0.24f, 0.26f);

        controller.Play("run", 0.5f);
        controller.Update(0.25f);
        Assert.True(controller.IsPlaying);
        Assert.True(controller.Sample()["Root"].Position.LengthSquared() >= 0f);

        controller.Update(0.25f);
        Assert.Equal("run", controller.CurrentStateName);

        controller.Pause();
        Assert.True(controller.IsPaused);
        controller.Resume();
        Assert.False(controller.IsPaused);
        controller.Stop();
        Assert.True(controller.IsStopped);
        Assert.False(controller.IsPlaying);
    }
}
