using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Mono3DGameEngine.Plugins.Common;

[Plugin("comfy-image-generation", "ComfyUI Image Generation")]
public sealed class ComfyImageGenerationPlugin : ComfyUIPlugin
{
    protected override PluginMetadata CreateMetadata() => new()
    {
        Id = "comfy-image-generation",
        Name = "ComfyUI Image Generation",
        Version = new Version(1, 0, 0),
        Author = "Mono3D Engine",
        Description = "Generates images by submitting ComfyUI prompt workflows.",
        MinEngineVersion = new Version(1, 0, 0),
        Tags = { "AI", "ComfyUI", "Image", "Generation" }
    };

    public Task<ComfyGenerationResult> GenerateImageAsync(
        JsonElement workflow,
        CancellationToken cancellationToken = default,
        string clientId = null) => GenerateAsync(workflow, cancellationToken, clientId);
}

[Plugin("comfy-material-generation", "ComfyUI Material and Texture Generation")]
public sealed class ComfyMaterialGenerationPlugin : ComfyUIPlugin
{
    protected override PluginMetadata CreateMetadata() => new()
    {
        Id = "comfy-material-generation",
        Name = "ComfyUI Material and Texture Generation",
        Version = new Version(1, 0, 0),
        Author = "Mono3D Engine",
        Description = "Generates PBR texture sets and material maps through ComfyUI workflows.",
        MinEngineVersion = new Version(1, 0, 0),
        Tags = { "AI", "ComfyUI", "Texture", "Material", "PBR" }
    };

    public Task<ComfyGenerationResult> GenerateTextureAsync(
        JsonElement workflow,
        CancellationToken cancellationToken = default,
        string clientId = null) => GenerateAsync(workflow, cancellationToken, clientId);

    public async Task GenerateAndWriteAsync(
        JsonElement workflow,
        string outputPath,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(outputPath))
            throw new ArgumentException("Output path cannot be empty.", nameof(outputPath));
        ComfyGenerationResult result = await GenerateTextureAsync(workflow, cancellationToken);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPath)) ?? Environment.CurrentDirectory);
        await File.WriteAllBytesAsync(outputPath, result.Bytes, cancellationToken);
    }
}

[Plugin("comfy-object-generation", "ComfyUI 3D Object Generation")]
public sealed class ComfyObjectGenerationPlugin : ComfyUIPlugin
{
    protected override PluginMetadata CreateMetadata() => new()
    {
        Id = "comfy-object-generation",
        Name = "ComfyUI 3D Object Generation",
        Version = new Version(1, 0, 0),
        Author = "Mono3D Engine",
        Description = "Generates 3D mesh assets by submitting ComfyUI 3D workflows.",
        MinEngineVersion = new Version(1, 0, 0),
        Tags = { "AI", "ComfyUI", "3D", "Mesh", "Object" }
    };

    public Task<ComfyGenerationResult> GenerateObjectAsync(
        JsonElement workflow,
        CancellationToken cancellationToken = default,
        string clientId = null) => GenerateAsync(workflow, cancellationToken, clientId);

    public async Task GenerateAndWriteAsync(
        JsonElement workflow,
        string outputPath,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(outputPath))
            throw new ArgumentException("Output path cannot be empty.", nameof(outputPath));
        ComfyGenerationResult result = await GenerateObjectAsync(workflow, cancellationToken);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPath)) ?? Environment.CurrentDirectory);
        await File.WriteAllBytesAsync(outputPath, result.Bytes, cancellationToken);
    }
}
