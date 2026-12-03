using System.Net;
using System.Net.Http;
using System.Text;
using Mono3DGameEngine.Plugins;
using Mono3DGameEngine.Plugins.Common;
using Mono3DGameEngine.Scene;
using Mono3DGameEngine.Scripting.Visual;
using Xunit;

namespace Mono3DGameEngine.GamePackage.Tests;

public class VisualXmlPluginTests
{
    [Fact]
    public void VisualScriptXmlRoundTripsNodesVariablesConnectionsAndDefaults()
    {
        var script = new VisualScript("Agent Graph")
        {
            Name = "Agent Graph"
        };
        script.SetDefaultVariable("Speed", 2f);

        OnUpdateNode update = script.AddNode<OnUpdateNode>();
        update.PositionX = 12f;
        update.PositionY = 34f;
        SetVariableNode set = script.AddNode<SetVariableNode>();
        set.VariableName = "Speed";
        script.Connect(update, "Out", set, "In");

        string xml = VisualScriptXml.Save(script);
        VisualScript restored = VisualScriptXml.Load(xml);

        Assert.Equal("Agent Graph", restored.Name);
        Assert.Equal(2f, restored.DefaultVariables["Speed"]);
        Assert.Equal(2, restored.Nodes.Count);
        Assert.Contains(restored.Nodes, node => node is OnUpdateNode);
        Assert.Contains(restored.Nodes, node => node is SetVariableNode setNode && setNode.VariableName == "Speed");
    }

    [Fact]
    public void VisualScriptComponentLoadsXmlAndAttachesToGameObject()
    {
        var gameObject = new GameObject("GraphOwner");
        var component = gameObject.AddComponent<VisualScriptComponent>();
        component.LoadXml("<VisualScript name='Test'><Variables /><Nodes><Node id='start' type='OnStartNode' x='1' y='2' /></Nodes><Connections /><PinDefaults /></VisualScript>");

        Assert.NotNull(component.Script);
        Assert.Single(component.Script.Nodes);
        Assert.Same(gameObject, component.GameObject);

        component.Initialize();
        Assert.True(component.Executor.IsRunning);
        component.Update(new Microsoft.Xna.Framework.GameTime());
        component.Destroy();
        Assert.False(component.Executor?.IsRunning == true);
    }

    [Fact]
    public void UnknownXmlNodeAndDuplicateNodeIdsAreRejected()
    {
        Assert.Throws<VisualScriptXmlException>(() => VisualScriptXml.Load(
            "<VisualScript name='Bad'><Nodes><Node id='x' type='UnknownNode' /></Nodes></VisualScript>"));
        Assert.Throws<VisualScriptXmlException>(() => VisualScriptXml.Load(
            "<VisualScript name='Bad'><Nodes><Node id='x' type='OnStartNode' /><Node id='x' type='OnUpdateNode' /></Nodes></VisualScript>"));
    }

    [Fact]
    public async Task MarketplacePluginRegistersBuiltInProvidersAndEnforcesSearchLimits()
    {
        var plugin = new MarketplacePlugin(new HttpClient(new StubHttpHandler()));
        var context = new PluginContext();
        plugin.OnLoad(context);

        Assert.True(context.HasService("MarketplaceAssets"));
        Assert.Equal(3, plugin.Providers.Count);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => plugin.SearchAsync("Poly Haven", "brick", 0));
        await Assert.ThrowsAsync<ArgumentException>(() => plugin.SearchAsync("Missing", "brick"));
    }

    [Fact]
    public void ComfyPluginsExposeTheExpectedServices()
    {
        Assert.Equal("comfy-image-generation", new ComfyImageGenerationPlugin().Metadata.Id);
        Assert.Equal("comfy-material-generation", new ComfyMaterialGenerationPlugin().Metadata.Id);
        Assert.Equal("comfy-object-generation", new ComfyObjectGenerationPlugin().Metadata.Id);
    }

    private sealed class StubHttpHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{}", Encoding.UTF8, "application/json")
            });
        }
    }
}
