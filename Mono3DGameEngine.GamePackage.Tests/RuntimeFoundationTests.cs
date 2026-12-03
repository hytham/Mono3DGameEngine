using System.Threading;
using Mono3DGameEngine.Core;
using Mono3DGameEngine.Scene;
using Xunit;

namespace Mono3DGameEngine.GamePackage.Tests;

public class RuntimeFoundationTests
{
    private sealed class StreamingScene : Mono3DGameEngine.Scene.Scene
    {
    }

    [Fact]
    public async Task SceneManagerLoadsAndUnloadsAdditiveScenesAsync()
    {
        var manager = new SceneManager();
        var loaded = false;
        var primary = new StreamingScene { Name = "primary" };
        manager.RegisterScene("primary", primary);

        Mono3DGameEngine.Scene.Scene additive = await manager.LoadAdditiveSceneAsync(
            "streamed",
            token =>
            {
                loaded = true;
                token.ThrowIfCancellationRequested();
                return Task.FromResult<Mono3DGameEngine.Scene.Scene>(new StreamingScene { Name = "streamed" });
            });

        Assert.True(loaded);
        Assert.Same(additive, manager.GetScene("streamed"));
        Assert.Contains(additive, manager.AdditiveScenes);

        await manager.UnloadAdditiveSceneAsync("streamed", unloadAction: _ => Task.CompletedTask);
        Assert.DoesNotContain(additive, manager.AdditiveScenes);
    }

    [Fact]
    public async Task SceneStreamingHonorsCancellation()
    {
        var manager = new SceneManager();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => manager.LoadAdditiveSceneAsync(
            "cancelled",
            token =>
            {
                token.ThrowIfCancellationRequested();
                return Task.FromResult<Mono3DGameEngine.Scene.Scene>(new StreamingScene());
            },
            cancellation.Token));
    }

    [Fact]
    public void EngineApiRegistryUsesExclusiveMaximumVersion()
    {
        var registry = new EngineApiRegistry("1.4.2");
        Assert.True(registry.IsCompatible("1.0.0", "2.0.0"));
        Assert.False(registry.IsCompatible("1.5.0", "2.0.0"));
        Assert.True(registry.IsCompatible("1.4.2", "1.5.0"));

        Assert.Throws<ArgumentException>(() => registry.IsCompatible("2.0.0", "2.0.0"));

        registry.MarkDeprecated("OldSceneLoader", "SceneManager.LoadSceneAsync");
        Assert.True(registry.IsDeprecated("OldSceneLoader"));
    }

    [Fact]
    public void EngineDiagnosticsExportsCrashHistoryJson()
    {
        var diagnostics = new EngineDiagnostics();
        var exception = new InvalidOperationException("fatal test");
        diagnostics.CaptureCrash(exception, "UnitTest");

        string json = diagnostics.ExportHistoryJson();
        Assert.Contains("UnitTest", json, StringComparison.Ordinal);
        Assert.Contains("InvalidOperationException", json, StringComparison.Ordinal);
        Assert.Contains("fatal test", json, StringComparison.Ordinal);
    }
}
