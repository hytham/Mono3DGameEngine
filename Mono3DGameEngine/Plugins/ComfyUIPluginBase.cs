using System;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Mono3DGameEngine.Plugins.Common;

public sealed class ComfyGenerationResult
{
    public string PromptId { get; init; }
    public string Status { get; init; }
    public byte[] Bytes { get; init; }
    public string FileName { get; init; }
    public string MimeType { get; init; }
}

public abstract class ComfyUIPlugin : Plugin
{
    private readonly HttpClient _http;
    private string _serverUrl;

    protected ComfyUIPlugin(HttpClient httpClient = null)
    {
        _http = httpClient ?? new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
    }

    public string ServerUrl => _serverUrl;

    public override void OnLoad(PluginContext context)
    {
        _serverUrl = context.GetSharedData<string>("ComfyUIServerUrl")?.TrimEnd('/') ?? "http://127.0.0.1:8188";
        context.RegisterService(Metadata.Id, this);
    }

    public override void OnReload(PluginContext context)
    {
        _serverUrl = context.GetSharedData<string>("ComfyUIServerUrl")?.TrimEnd('/') ?? _serverUrl;
    }

    public override void OnUnload(PluginContext context)
    {
        context.UnregisterService(Metadata.Id);
    }

    public async Task<ComfyGenerationResult> GenerateAsync(
        JsonElement workflow,
        CancellationToken cancellationToken = default,
        string clientId = null)
    {
        if (_serverUrl == null)
            throw new InvalidOperationException("ComfyUI plugin is not loaded.");

        var request = new
        {
            prompt = workflow,
            client_id = string.IsNullOrWhiteSpace(clientId) ? Guid.NewGuid().ToString("N") : clientId
        };
        using HttpRequestMessage httpRequest = new(HttpMethod.Post, _serverUrl + "/prompt")
        {
            Content = new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json")
        };
        using HttpResponseMessage response = await _http.SendAsync(httpRequest, cancellationToken);
        string responseText = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"ComfyUI rejected the generation prompt: {(int)response.StatusCode} {responseText}");

        using JsonDocument submitted = JsonDocument.Parse(responseText);
        string promptId = submitted.RootElement.GetProperty("prompt_id").GetString()
            ?? throw new InvalidOperationException("ComfyUI response did not contain prompt_id.");

        while (!cancellationToken.IsCancellationRequested)
        {
            await Task.Delay(500, cancellationToken);
            using HttpResponseMessage historyResponse = await _http.GetAsync(_serverUrl + "/history/" + promptId, cancellationToken);
            string historyText = await historyResponse.Content.ReadAsStringAsync(cancellationToken);
            if (!historyResponse.IsSuccessStatusCode)
                continue;

            using JsonDocument history = JsonDocument.Parse(historyText);
            if (!history.RootElement.TryGetProperty(promptId, out JsonElement entry))
                continue;
            if (entry.TryGetProperty("status", out JsonElement statusElement) &&
                statusElement.TryGetProperty("status_str", out JsonElement statusText) &&
                statusText.GetString() == "error")
                throw new InvalidOperationException("ComfyUI generation failed: " + entry.ToString());

            if (!entry.TryGetProperty("outputs", out JsonElement outputs))
                continue;

            foreach (JsonProperty nodeOutput in outputs.EnumerateObject())
            {
                foreach (JsonProperty output in nodeOutput.Value.EnumerateObject())
                {
                    if (output.Value.ValueKind != JsonValueKind.Array)
                        continue;
                    foreach (JsonElement item in output.Value.EnumerateArray())
                    {
                        if (!item.TryGetProperty("filename", out JsonElement fileNameElement))
                            continue;
                        string fileName = fileNameElement.GetString();
                        string subfolder = item.TryGetProperty("subfolder", out JsonElement subfolderElement) ? subfolderElement.GetString() : string.Empty;
                        string type = item.TryGetProperty("type", out JsonElement typeElement) ? typeElement.GetString() : "output";
                        byte[] bytes = await DownloadOutputAsync(fileName, subfolder, type, cancellationToken);
                        return new ComfyGenerationResult
                        {
                            PromptId = promptId,
                            Status = "success",
                            Bytes = bytes,
                            FileName = fileName,
                            MimeType = GuessMimeType(fileName)
                        };
                    }
                }
            }
        }

        throw new OperationCanceledException(cancellationToken);
    }

    private async Task<byte[]> DownloadOutputAsync(string fileName, string subfolder, string type, CancellationToken cancellationToken)
    {
        string query = "?filename=" + Uri.EscapeDataString(fileName);
        if (!string.IsNullOrEmpty(subfolder)) query += "&subfolder=" + Uri.EscapeDataString(subfolder);
        if (!string.IsNullOrEmpty(type)) query += "&type=" + Uri.EscapeDataString(type);
        using HttpResponseMessage response = await _http.GetAsync(_serverUrl + "/view" + query, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsByteArrayAsync(cancellationToken);
    }

    private static string GuessMimeType(string fileName)
    {
        string extension = Path.GetExtension(fileName)?.ToLowerInvariant();
        return extension switch
        {
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".webp" => "image/webp",
            ".glb" => "model/gltf-binary",
            ".gltf" => "model/gltf+json",
            ".obj" => "text/plain",
            ".mp4" => "video/mp4",
            _ => "application/octet-stream"
        };
    }
}
