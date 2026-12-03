using Mono3DGameEngine.Graphics;
using Xunit;

namespace Mono3DGameEngine.GamePackage.Tests;

public class RuntimeRenderGraphTests
{
    [Fact]
    public void RenderGraphCompilesAndExecutesResourceDependencies()
    {
        var graph = new RenderGraph();
        RenderResourceHandle color = graph.CreateResource("Color", RenderResourceType.RenderTarget);
        RenderResourceHandle composite = graph.CreateResource("Composite", RenderResourceType.RenderTarget);

        var execution = new List<string>();
        graph.AddPass("Opaque", () => execution.Add("opaque")).WritesResource(color);
        graph.AddPass("Post", () => execution.Add("post")).ReadsResource(color).WritesResource(composite);

        RenderGraphStatistics stats = graph.CompileAndExecute();

        Assert.Equal(new[] { "opaque", "post" }, execution);
        Assert.Equal(2, stats.PassCount);
        Assert.Equal(2, stats.ResourceCount);
        Assert.Equal(2, stats.ExecutedPassCount);

        graph.RecordDrawCall("Opaque", 3);
        graph.RecordDrawCall("Post", 2);
        Assert.Equal(5, graph.Compile().DrawCallCount);
    }

    [Fact]
    public void RenderGraphRejectsUndeclaredResourcesAndDuplicateWriters()
    {
        var graph = new RenderGraph();
        RenderResourceHandle color = graph.CreateResource("Color", RenderResourceType.RenderTarget);
        graph.AddPass("A").WritesResource(color);
        graph.AddPass("B").WritesResource(color);

        Assert.Throws<InvalidOperationException>(() => graph.Compile());

        var invalid = new RenderGraph();
        invalid.AddPass("Bad").ReadsResource(new RenderResourceHandle("Missing", RenderResourceType.Texture));
        Assert.Throws<InvalidOperationException>(() => invalid.Compile());
    }

    [Fact]
    public void RenderGraphRejectsCyclesAndInvalidFrameArguments()
    {
        var graph = new RenderGraph();
        RenderResourceHandle a = graph.CreateResource("A", RenderResourceType.RenderTarget);
        RenderResourceHandle b = graph.CreateResource("B", RenderResourceType.RenderTarget);
        graph.AddPass("One").ReadsResource(b).WritesResource(a);
        graph.AddPass("Two").ReadsResource(a).WritesResource(b);

        Assert.Throws<InvalidOperationException>(() => graph.Compile());

        Assert.Throws<ArgumentOutOfRangeException>(() => graph.RecordDrawCall("One", 0));
        Assert.Throws<InvalidOperationException>(() => graph.RecordDrawCall("Missing", 1));

        var clean = new RenderGraph();
        clean.AddPass("Clean");
        clean.RecordDrawCall("Clean", 2);
        clean.ResetFrame();
        Assert.Equal(0, clean.Compile().DrawCallCount);
    }
}
