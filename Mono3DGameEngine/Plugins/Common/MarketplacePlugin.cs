using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Mono3DGameEngine.Plugins.Common;

public sealed record MarketplaceAsset(string Provider, string Id, string Name, string DownloadUrl, string License, long SizeBytes = 0);

public interface IMarketplaceProvider
{
    string Name { get; }
    Task<IReadOnlyList<MarketplaceAsset>> SearchAsync(string query, int limit, CancellationToken cancellationToken);
}

[Plugin("marketplace-assets", "Open Marketplace Asset Loader")]
public sealed class MarketplacePlugin : Plugin
{
    private readonly HttpClient _http;
    private readonly Dictionary<string, IMarketplaceProvider> _providers = new(StringComparer.OrdinalIgnoreCase);

    public MarketplacePlugin() : this(new HttpClient()) { }

    public MarketplacePlugin(HttpClient httpClient)
    {
        _http = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
    }

    protected override PluginMetadata CreateMetadata() => new()
    {
        Id = "marketplace-assets",
        Name = "Open Marketplace Asset Loader",
        Version = new Version(1, 0, 0),
        Author = "Mono3D Engine",
        Description = "Loads openly licensed assets from configurable marketplace providers.",
        MinEngineVersion = new Version(1, 0, 0),
        Tags = { "Assets", "Marketplace", "Open Source", "Free" }
    };

    public IReadOnlyCollection<IMarketplaceProvider> Providers => _providers.Values;

    public override void OnLoad(PluginContext context)
    {
        RegisterProvider(new PolyHavenProvider(_http));
        RegisterProvider(new KenneyProvider(_http));
        RegisterProvider(new OpenGameArtProvider(_http));
        context.RegisterService("MarketplaceAssets", this);
    }

    public override void OnUnload(PluginContext context)
    {
        context.UnregisterService("MarketplaceAssets");
    }

    public void RegisterProvider(IMarketplaceProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        if (string.IsNullOrWhiteSpace(provider.Name))
            throw new ArgumentException("Marketplace provider name cannot be empty.", nameof(provider));
        _providers[provider.Name] = provider;
    }

    public async Task<IReadOnlyList<MarketplaceAsset>> SearchAsync(
        string provider,
        string query,
        int limit = 20,
        CancellationToken cancellationToken = default)
    {
        if (limit <= 0 || limit > 200)
            throw new ArgumentOutOfRangeException(nameof(limit), "Limit must be between 1 and 200.");
        if (string.IsNullOrWhiteSpace(query))
            throw new ArgumentException("Search query cannot be empty.", nameof(query));
        if (!_providers.TryGetValue(provider, out IMarketplaceProvider marketplace))
            throw new ArgumentException($"Marketplace provider '{provider}' is not registered.", nameof(provider));
        return await marketplace.SearchAsync(query, limit, cancellationToken);
    }

    public async Task<string> DownloadAssetAsync(
        MarketplaceAsset asset,
        string destinationDirectory,
        CancellationToken cancellationToken = default,
        bool verifyLicense = true)
    {
        ArgumentNullException.ThrowIfNull(asset);
        if (string.IsNullOrWhiteSpace(asset.DownloadUrl))
            throw new ArgumentException("Asset download URL cannot be empty.", nameof(asset));
        if (string.IsNullOrWhiteSpace(asset.License))
            throw new ArgumentException("Asset license metadata is required.", nameof(asset));
        if (!Uri.TryCreate(asset.DownloadUrl, UriKind.Absolute, out Uri uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            throw new ArgumentException("Asset download URL must be HTTP or HTTPS.", nameof(asset));
        if (verifyLicense && (asset.License.Contains("unknown", StringComparison.OrdinalIgnoreCase) || asset.License.Contains("proprietary", StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Asset license is unknown or proprietary; download was blocked.");

        Directory.CreateDirectory(destinationDirectory);
        string fileName = string.IsNullOrWhiteSpace(asset.Name)
            ? $"{asset.Provider}-{asset.Id}"
            : Path.GetFileName(asset.Name);
        if (string.IsNullOrWhiteSpace(fileName))
            fileName = $"{asset.Provider}-{asset.Id}";
        foreach (char invalid in Path.GetInvalidFileNameChars())
            fileName = fileName.Replace(invalid, '_');

        string destination = Path.Combine(destinationDirectory, fileName);
        using HttpResponseMessage response = await _http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        await using Stream source = await response.Content.ReadAsStreamAsync(cancellationToken);
        await using var destinationStream = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await source.CopyToAsync(destinationStream, cancellationToken);

        await WriteLicenseSidecarAsync(destination, asset);
        return destination;
    }

    private static async Task WriteLicenseSidecarAsync(string assetPath, MarketplaceAsset asset)
    {
        string json = JsonSerializer.Serialize(new
        {
            provider = asset.Provider,
            id = asset.Id,
            name = asset.Name,
            license = asset.License,
            source = asset.DownloadUrl
        }, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(assetPath + ".license.json", json);
    }
}

public sealed class PolyHavenProvider : IMarketplaceProvider
{
    private readonly HttpClient _http;
    public string Name => "Poly Haven";

    public PolyHavenProvider(HttpClient http) => _http = http;

    public async Task<IReadOnlyList<MarketplaceAsset>> SearchAsync(string query, int limit, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _http.GetAsync("https://api.polyhaven.com/assets?t=" + Uri.EscapeDataString(query), cancellationToken);
        response.EnsureSuccessStatusCode();
        using JsonDocument document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        var results = new List<MarketplaceAsset>();
        foreach (JsonProperty property in document.RootElement.EnumerateObject())
        {
            if (results.Count >= limit)
                break;
            JsonElement value = property.Value;
            string id = property.Name;
            string name = value.TryGetProperty("name", out JsonElement nameElement) ? nameElement.GetString() ?? id : id;
            results.Add(new MarketplaceAsset(Name, id, name, "https://api.polyhaven.com/files/" + id, "CC0 / Poly Haven license"));
        }
        return results;
    }
}

public sealed class KenneyProvider : IMarketplaceProvider
{
    private readonly HttpClient _http;
    public string Name => "Kenney";

    public KenneyProvider(HttpClient http) => _http = http;

    public Task<IReadOnlyList<MarketplaceAsset>> SearchAsync(string query, int limit, CancellationToken cancellationToken)
    {
        var results = new List<MarketplaceAsset>
        {
            new MarketplaceAsset(Name, Uri.EscapeDataString(query), query + ".zip", "https://kenney.nl/assets/", "CC0 / Kenney assets license")
        };
        return Task.FromResult<IReadOnlyList<MarketplaceAsset>>(results);
    }
}

public sealed class OpenGameArtProvider : IMarketplaceProvider
{
    private readonly HttpClient _http;
    public string Name => "OpenGameArt";

    public OpenGameArtProvider(HttpClient http) => _http = http;

    public Task<IReadOnlyList<MarketplaceAsset>> SearchAsync(string query, int limit, CancellationToken cancellationToken)
    {
        string catalogUrl = "https://opengameart.org/art-search-advanced?keys=" + Uri.EscapeDataString(query);
        var results = new List<MarketplaceAsset>
        {
            new MarketplaceAsset(Name, Uri.EscapeDataString(query), query, catalogUrl, "License varies - inspect per-asset license before download")
        };
        return Task.FromResult<IReadOnlyList<MarketplaceAsset>>(results);
    }
}
