using System;
using System.Collections.Generic;
using System.IO;
using LibVLCSharp.Shared;

namespace Mono3DGameEngine.Plugins.Common;

public enum VideoSourceKind
{
    LocalFile,
    HttpUrl,
    LiveStream
}

public sealed record VideoSource(string Id, VideoSourceKind Kind, string Location);

[Plugin("streamed-video-player", "Streamed and Live Video Player")]
public sealed class StreamedVideoPlayerPlugin : Plugin, IDisposable
{
    private readonly Dictionary<string, Media> _media = new(StringComparer.Ordinal);
    private LibVLC _libVlc;
    private MediaPlayer _player;
    private bool _isPaused;

    protected override PluginMetadata CreateMetadata() => new()
    {
        Id = "streamed-video-player",
        Name = "Streamed and Live Video Player",
        Version = new Version(1, 0, 0),
        Author = "Mono3D Engine",
        Description = "Plays local files, HTTP streams, HLS/DASH, and live RTSP/HTTP sources using LibVLC.",
        MinEngineVersion = new Version(1, 0, 0),
        Tags = { "Video", "Stream", "HLS", "RTSP", "Live", "Playback" }
    };

    public override void OnLoad(PluginContext context)
    {
        _libVlc = new LibVLC();
        _player = new MediaPlayer(_libVlc);
        context.RegisterService("StreamedVideoPlayer", this);
    }

    public void LoadSource(VideoSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (string.IsNullOrWhiteSpace(source.Location))
            throw new ArgumentException("Video source location cannot be empty.", nameof(source));

        if (source.Kind == VideoSourceKind.LocalFile)
        {
            string fullPath = Path.GetFullPath(source.Location);
            if (!File.Exists(fullPath))
                throw new FileNotFoundException("Video source file was not found.", fullPath);
            source = source with { Location = fullPath };
        }
        else
        {
            if (!Uri.TryCreate(source.Location, UriKind.Absolute, out Uri uri))
                throw new ArgumentException("Live/HTTP video source must be an absolute URI.", nameof(source));
            if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps &&
                !source.Location.StartsWith("rtsp://", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Unsupported video source URI scheme.", nameof(source));
        }

        if (_media.TryGetValue(source.Id, out Media oldMedia))
        {
            oldMedia.Dispose();
            _media.Remove(source.Id);
        }

        Media media = source.Kind == VideoSourceKind.LocalFile
            ? new Media(_libVlc, new Uri(source.Location))
            : new Media(_libVlc, source.Location, FromType.FromLocation);
        _media[source.Id] = media;
    }

    public bool Play(string sourceId)
    {
        if (!_media.TryGetValue(sourceId, out Media media))
            throw new ArgumentException($"Video source '{sourceId}' was not loaded.", nameof(sourceId));
        _player.Media = media;
        return _player.Play();
    }

    public void Pause()
    {
        _player.Pause();
        _isPaused = true;
    }
    public void Resume()
    {
        if (_isPaused)
        {
            _player.Play();
            _isPaused = false;
        }
    }
    public void Stop()
    {
        _player.Stop();
        _isPaused = false;
    }

    public void SetVolume(int volume)
    {
        if (volume < 0 || volume > 100)
            throw new ArgumentOutOfRangeException(nameof(volume), "Volume must be between 0 and 100.");
        _player.Volume = volume;
    }

    public void Seek(long milliseconds)
    {
        if (milliseconds < 0)
            throw new ArgumentOutOfRangeException(nameof(milliseconds));
        _player.Time = milliseconds;
    }

    public long PositionMilliseconds => _player.Time;
    public long DurationMilliseconds => _player.Length;
    public int Volume => _player.Volume;
    public bool IsPlaying => _player.IsPlaying;
    public bool IsPaused => _isPaused;

    public bool TakeSnapshot(string outputPath, uint width = 1280, uint height = 720)
    {
        if (string.IsNullOrWhiteSpace(outputPath))
            throw new ArgumentException("Snapshot path cannot be empty.", nameof(outputPath));
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPath)) ?? Environment.CurrentDirectory);
        return _player.TakeSnapshot(0, outputPath, width, height);
    }

    public override void OnUnload(PluginContext context)
    {
        Stop();
        _player?.Dispose();
        foreach (Media media in _media.Values)
            media.Dispose();
        _media.Clear();
        _libVlc?.Dispose();
        context.UnregisterService("StreamedVideoPlayer");
    }

    public void Dispose()
    {
        Stop();
        _player?.Dispose();
        foreach (Media media in _media.Values)
            media.Dispose();
        _media.Clear();
        _libVlc?.Dispose();
    }
}
