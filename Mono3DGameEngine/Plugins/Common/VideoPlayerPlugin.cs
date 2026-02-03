using Mono3DGameEngine.Plugins;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Media;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Mono3DGameEngine.Plugins.Common
{
    // Note: Video and VideoPlayer are not available in MonoGame.Framework.DesktopGL
    // These are stub implementations. For actual video playback, use platform-specific implementations
    // or third-party video libraries compatible with MonoGame.
    
    /// <summary>
    /// Stub implementation of Video class (not available in DesktopGL)
    /// </summary>
    public class Video : IDisposable
    {
        public TimeSpan Duration { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public float FramesPerSecond { get; set; }
        public VideoSoundtrackType VideoSoundtrackType { get; set; }
        public void Dispose() { }
    }
    
    /// <summary>
    /// Stub implementation of VideoPlayer class (not available in DesktopGL)
    /// </summary>
    public class VideoPlayer : IDisposable
    {
        public MediaState State { get; private set; } = MediaState.Stopped;
        public float Volume { get; set; } = 1f;
        public TimeSpan PlayPosition { get; private set; } = TimeSpan.Zero;
        
        public void Play(Video video) { State = MediaState.Playing; }
        public void Pause() { State = MediaState.Paused; }
        public void Resume() { State = MediaState.Playing; }
        public void Stop() { State = MediaState.Stopped; PlayPosition = TimeSpan.Zero; }
        public Texture2D GetTexture() { return null; }
        public void Dispose() { }
    }

    /// <summary>
    /// Video player plugin for playing video files, cutscenes, and in-game video content.
    /// </summary>
    [Plugin("video-player", "Video Player")]
    public class VideoPlayerPlugin : Plugin
    {
        private Dictionary<string, Video> videos;
        private Dictionary<string, VideoPlayerData> videoPlayers;
        private VideoPlayerData currentPlayer;
        private string currentVideoId;
        private Texture2D videoTexture;
        private GraphicsDevice graphicsDevice;
        private List<VideoPlaylistItem> playlist;
        private int currentPlaylistIndex = -1;
        private bool playlistMode = false;
        private Dictionary<string, List<Subtitle>> subtitles;
        private float videoVolume = 1f;
        private bool videosEnabled = true;

        protected override PluginMetadata CreateMetadata()
        {
            return new PluginMetadata
            {
                Id = "video-player",
                Name = "Video Player",
                Version = new Version(1, 0, 0),
                Author = "Engine Developer",
                Description = "Video playback system for cutscenes, in-game videos, and media content",
                MinEngineVersion = new Version(1, 0, 0),
                Tags = { "Video", "Media", "Cutscenes", "Playback" }
            };
        }

        public override void OnLoad(PluginContext context)
        {
            context.LogInfo("Video Player plugin loading...");
            
            videos = new Dictionary<string, Video>();
            videoPlayers = new Dictionary<string, VideoPlayerData>();
            playlist = new List<VideoPlaylistItem>();
            subtitles = new Dictionary<string, List<Subtitle>>();
            
            // Get graphics device from shared data
            graphicsDevice = context.GetSharedData<GraphicsDevice>("GraphicsDevice");
            
            context.RegisterService("VideoPlayer", this);
        }

        public override void OnInitialize(PluginContext context)
        {
            context.LogInfo("Video Player initialized");
            
            // Subscribe to events
            context.Subscribe(OnVideoEvent);
            
            // Load video settings
            LoadVideoSettings(context);
        }

        private void LoadVideoSettings(PluginContext context)
        {
            var settings = context.GetSharedData<VideoSettings>("VideoSettings");
            if (settings != null)
            {
                videoVolume = settings.VideoVolume;
                videosEnabled = settings.VideosEnabled;
            }
        }

        private void OnVideoEvent(PluginEvent evt)
        {
            switch (evt.EventType)
            {
                case "PlayVideo":
                    var videoId = evt.GetData<string>("VideoId");
                    var loop = evt.GetData<bool?>("Loop") ?? false;
                    PlayVideo(videoId, loop);
                    break;
                    
                case "PauseVideo":
                    PauseVideo();
                    break;
                    
                case "ResumeVideo":
                    ResumeVideo();
                    break;
                    
                case "StopVideo":
                    StopVideo();
                    break;
            }
        }

        public override void OnUpdate(PluginContext context, float deltaTime)
        {
            if (currentPlayer == null) return;
            
            var player = currentPlayer.Player;
            
            // Update video texture
            if (player.State == MediaState.Playing)
            {
                videoTexture = player.GetTexture();
                context.SetSharedData("CurrentVideoTexture", videoTexture);
            }
            
            // Check if video finished
            if (player.State == MediaState.Stopped && currentPlayer.WasPlaying)
            {
                OnVideoFinished(context);
            }
            
            currentPlayer.WasPlaying = (player.State == MediaState.Playing);
            
            // Update subtitles
            UpdateSubtitles(context);
            
            // Update playlist
            if (playlistMode && player.State == MediaState.Stopped)
            {
                PlayNextInPlaylist();
            }
        }

        private void OnVideoFinished(PluginContext context)
        {
            // Broadcast video finished event
            var evt = new PluginEvent("VideoFinished", Metadata.Id);
            evt.SetData("VideoId", currentVideoId);
            context.BroadcastEvent(evt);
            
            // Handle looping
            if (currentPlayer.IsLooping)
            {
                PlayVideo(currentVideoId, true);
            }
        }

        private void UpdateSubtitles(PluginContext context)
        {
            if (currentVideoId == null || currentPlayer == null) return;
            
            if (subtitles.TryGetValue(currentVideoId, out var subs))
            {
                var currentTime = currentPlayer.Player.PlayPosition;
                var currentSub = subs.FirstOrDefault(s => 
                    currentTime >= s.StartTime && currentTime <= s.EndTime);
                
                if (currentSub != null)
                {
                    context.SetSharedData("CurrentSubtitle", currentSub.Text);
                }
                else
                {
                    context.SetSharedData("CurrentSubtitle", null);
                }
            }
        }

        // Video Management
        public void LoadVideo(string id, Video video)
        {
            videos[id] = video;
            
            // Create video player for this video
            var playerData = new VideoPlayerData
            {
                Player = new VideoPlayer(),
                Video = video
            };
            videoPlayers[id] = playerData;
        }

        public void UnloadVideo(string id)
        {
            if (currentVideoId == id)
                StopVideo();
                
            if (videoPlayers.TryGetValue(id, out var playerData))
            {
                playerData.Player.Dispose();
                videoPlayers.Remove(id);
            }
            
            if (videos.ContainsKey(id))
            {
                videos.Remove(id);
            }
        }

        // Playback Control
        public void PlayVideo(string id, bool loop = false)
        {
            if (!videosEnabled) return;
            
            if (!videoPlayers.TryGetValue(id, out var playerData))
                return;
            
            // Stop current video if playing
            if (currentPlayer != null)
            {
                currentPlayer.Player.Stop();
            }
            
            currentVideoId = id;
            currentPlayer = playerData;
            currentPlayer.IsLooping = loop;
            
            var player = currentPlayer.Player;
            player.Volume = videoVolume;
            player.Play(playerData.Video);
        }

        public void PauseVideo()
        {
            if (currentPlayer != null)
            {
                currentPlayer.Player.Pause();
            }
        }

        public void ResumeVideo()
        {
            if (currentPlayer != null && currentPlayer.Player.State == MediaState.Paused)
            {
                currentPlayer.Player.Resume();
            }
        }

        public void StopVideo()
        {
            if (currentPlayer != null)
            {
                currentPlayer.Player.Stop();
                currentVideoId = null;
                videoTexture = null;
            }
        }

        // Playlist Management
        public void CreatePlaylist(params string[] videoIds)
        {
            playlist.Clear();
            foreach (var id in videoIds)
            {
                if (videos.ContainsKey(id))
                {
                    playlist.Add(new VideoPlaylistItem { VideoId = id, Loop = false });
                }
            }
        }

        public void AddToPlaylist(string videoId, bool loop = false)
        {
            if (videos.ContainsKey(videoId))
            {
                playlist.Add(new VideoPlaylistItem { VideoId = videoId, Loop = loop });
            }
        }

        public void PlayPlaylist(bool shuffle = false)
        {
            if (playlist.Count == 0) return;
            
            playlistMode = true;
            currentPlaylistIndex = 0;
            
            if (shuffle)
            {
                ShufflePlaylist();
            }
            
            var firstVideo = playlist[0];
            PlayVideo(firstVideo.VideoId, firstVideo.Loop);
        }

        public void PlayNextInPlaylist()
        {
            if (!playlistMode || playlist.Count == 0) return;
            
            currentPlaylistIndex++;
            if (currentPlaylistIndex >= playlist.Count)
            {
                playlistMode = false;
                currentPlaylistIndex = -1;
                StopVideo();
                return;
            }
            
            var nextVideo = playlist[currentPlaylistIndex];
            PlayVideo(nextVideo.VideoId, nextVideo.Loop);
        }

        public void PlayPreviousInPlaylist()
        {
            if (!playlistMode || playlist.Count == 0) return;
            
            currentPlaylistIndex--;
            if (currentPlaylistIndex < 0)
            {
                currentPlaylistIndex = 0;
            }
            
            var prevVideo = playlist[currentPlaylistIndex];
            PlayVideo(prevVideo.VideoId, prevVideo.Loop);
        }

        public void StopPlaylist()
        {
            playlistMode = false;
            currentPlaylistIndex = -1;
            StopVideo();
        }

        private void ShufflePlaylist()
        {
            var random = new Random();
            playlist = playlist.OrderBy(x => random.Next()).ToList();
        }

        // Subtitle Management
        public void LoadSubtitles(string videoId, List<Subtitle> subs)
        {
            subtitles[videoId] = subs;
        }

        public void LoadSubtitlesFromSRT(string videoId, string srtContent)
        {
            var subs = ParseSRT(srtContent);
            subtitles[videoId] = subs;
        }

        private List<Subtitle> ParseSRT(string srtContent)
        {
            var result = new List<Subtitle>();
            var blocks = srtContent.Split(new[] { "\r\n\r\n", "\n\n" }, StringSplitOptions.RemoveEmptyEntries);
            
            foreach (var block in blocks)
            {
                var lines = block.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
                if (lines.Length < 3) continue;
                
                // Parse timestamp line (e.g., "00:00:01,000 --> 00:00:04,000")
                var timestamps = lines[1].Split(new[] { " --> " }, StringSplitOptions.None);
                if (timestamps.Length != 2) continue;
                
                var startTime = ParseSRTTimestamp(timestamps[0]);
                var endTime = ParseSRTTimestamp(timestamps[1]);
                var text = string.Join("\n", lines.Skip(2));
                
                result.Add(new Subtitle
                {
                    StartTime = startTime,
                    EndTime = endTime,
                    Text = text
                });
            }
            
            return result;
        }

        private TimeSpan ParseSRTTimestamp(string timestamp)
        {
            // Format: 00:00:01,000
            var parts = timestamp.Split(':');
            if (parts.Length != 3) return TimeSpan.Zero;
            
            int hours = int.Parse(parts[0]);
            int minutes = int.Parse(parts[1]);
            var secondsParts = parts[2].Split(',');
            int seconds = int.Parse(secondsParts[0]);
            int milliseconds = int.Parse(secondsParts[1]);
            
            return new TimeSpan(0, hours, minutes, seconds, milliseconds);
        }

        // Volume Control
        public void SetVideoVolume(float volume)
        {
            videoVolume = MathHelper.Clamp(volume, 0f, 1f);
            if (currentPlayer != null)
            {
                currentPlayer.Player.Volume = videoVolume;
            }
        }

        public float VideoVolume => videoVolume;

        // Playback Properties
        public bool IsPlaying => currentPlayer?.Player.State == MediaState.Playing;
        public bool IsPaused => currentPlayer?.Player.State == MediaState.Paused;
        public bool IsStopped => currentPlayer?.Player.State == MediaState.Stopped;
        public string CurrentVideoId => currentVideoId;
        public Texture2D CurrentTexture => videoTexture;
        
        public TimeSpan CurrentPosition => currentPlayer?.Player.PlayPosition ?? TimeSpan.Zero;
        public TimeSpan VideoDuration => currentPlayer?.Video.Duration ?? TimeSpan.Zero;
        public float ProgressPercentage => VideoDuration.TotalSeconds > 0 
            ? (float)(CurrentPosition.TotalSeconds / VideoDuration.TotalSeconds) 
            : 0f;

        // Seeking
        public void Seek(TimeSpan position)
        {
            // Note: VideoPlayer in MonoGame doesn't support seeking directly
            // This is a limitation of the framework
            // You would need to stop and restart the video
        }

        public void SkipForward(TimeSpan amount)
        {
            // Not directly supported by MonoGame VideoPlayer
        }

        public void SkipBackward(TimeSpan amount)
        {
            // Not directly supported by MonoGame VideoPlayer
        }

        // Video Information
        public VideoInfo GetVideoInfo(string id)
        {
            if (!videos.TryGetValue(id, out var video))
                return null;
            
            return new VideoInfo
            {
                Id = id,
                Duration = video.Duration,
                Width = video.Width,
                Height = video.Height,
                FramesPerSecond = video.FramesPerSecond,
                VideoSoundtrackType = video.VideoSoundtrackType
            };
        }

        // Enable/Disable
        public void SetVideosEnabled(bool enabled)
        {
            videosEnabled = enabled;
            if (!enabled)
            {
                StopVideo();
            }
        }

        // Advanced Features
        public void PlayVideoInRegion(string id, Rectangle region, bool loop = false)
        {
            PlayVideo(id, loop);
            // Store region for rendering
            // This would be used by your rendering system
        }

        public void SetPlaybackSpeed(float speed)
        {
            // Not supported by MonoGame VideoPlayer
            // Would require custom video decoding
        }

        // Cleanup
        public override void OnUnload(PluginContext context)
        {
            // Stop and dispose all video players
            foreach (var playerData in videoPlayers.Values)
            {
                playerData.Player.Stop();
                playerData.Player.Dispose();
            }
            
            videoPlayers.Clear();
            videos.Clear();
            playlist.Clear();
            subtitles.Clear();
            
            context.UnregisterService("VideoPlayer");
            context.LogInfo("Video Player unloaded");
        }

        // Settings
        public VideoSettings GetSettings()
        {
            return new VideoSettings
            {
                VideoVolume = videoVolume,
                VideosEnabled = videosEnabled
            };
        }

        public void ApplySettings(VideoSettings settings)
        {
            videoVolume = settings.VideoVolume;
            videosEnabled = settings.VideosEnabled;
            
            if (currentPlayer != null)
            {
                currentPlayer.Player.Volume = videoVolume;
            }
        }
    }

    public class VideoPlayerData
    {
        public VideoPlayer Player { get; set; }
        public Video Video { get; set; }
        public bool IsLooping { get; set; }
        public bool WasPlaying { get; set; }
    }

    public class VideoPlaylistItem
    {
        public string VideoId { get; set; }
        public bool Loop { get; set; }
    }

    public class Subtitle
    {
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public string Text { get; set; }
    }

    public class VideoInfo
    {
        public string Id { get; set; }
        public TimeSpan Duration { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public float FramesPerSecond { get; set; }
        public VideoSoundtrackType VideoSoundtrackType { get; set; }
    }

    public class VideoSettings
    {
        public float VideoVolume { get; set; } = 1f;
        public bool VideosEnabled { get; set; } = true;
    }
}
