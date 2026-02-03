# Video Player Plugin - Complete Guide

## Overview

The Video Player Plugin provides comprehensive video playback functionality for the Mono3D Game Engine. Perfect for cutscenes, in-game displays, background videos, and multimedia content.

## Features

✅ **Video Playback** - Play, pause, resume, and stop videos  
✅ **Looping** - Continuous video playback  
✅ **Playlist Support** - Queue multiple videos  
✅ **Subtitle System** - SRT subtitle file support  
✅ **Volume Control** - Independent video volume  
✅ **Texture Rendering** - Get video frames as textures  
✅ **Video Information** - Query duration, resolution, FPS  
✅ **Event System** - Video playback events  
✅ **Settings Persistence** - Save/load preferences  

## Quick Start

```csharp
using Mono3DGameEngine.Plugins;
using Mono3DGameEngine.Plugins.Examples;
using Microsoft.Xna.Framework.Media;

// Load the plugin
pluginManager.LoadPlugin(typeof(VideoPlayerPlugin));
pluginManager.InitializePlugins();

// Get the video player service
var videoPlugin = pluginManager.GetPlugin("video-player");
var video = videoPlugin.Instance as VideoPlayerPlugin;
```

## Loading Videos

### Load Video from Content

```csharp
// Load video from content pipeline
Video introVideo = Content.Load<Video>("Videos/intro");
Video cutscene1 = Content.Load<Video>("Videos/cutscene_1");
Video creditsVideo = Content.Load<Video>("Videos/credits");

// Register with video player
video.LoadVideo("intro", introVideo);
video.LoadVideo("cutscene1", cutscene1);
video.LoadVideo("credits", creditsVideo);
```

### Unload Videos

```csharp
// Unload specific video
video.UnloadVideo("intro");

// This stops the video if playing and frees resources
```

## Playing Videos

### Basic Playback

```csharp
// Play a video once
video.PlayVideo("intro");

// Play a video in a loop
video.PlayVideo("background_loop", loop: true);
```

### Control Playback

```csharp
// Pause video
video.PauseVideo();

// Resume paused video
video.ResumeVideo();

// Stop video
video.StopVideo();
```

### Check Playback State

```csharp
if (video.IsPlaying)
{
    Console.WriteLine("Video is playing");
}

if (video.IsPaused)
{
    Console.WriteLine("Video is paused");
}

if (video.IsStopped)
{
    Console.WriteLine("Video is stopped");
}

// Get current video ID
string currentVideo = video.CurrentVideoId;
```

## Rendering Video

### Get Video Texture

```csharp
// In your Draw method
protected override void Draw(GameTime gameTime)
{
    GraphicsDevice.Clear(Color.Black);
    
    // Get current video frame as texture
    var videoTexture = video.CurrentTexture;
    
    if (videoTexture != null)
    {
        spriteBatch.Begin();
        
        // Draw fullscreen
        spriteBatch.Draw(videoTexture, 
            new Rectangle(0, 0, GraphicsDevice.Viewport.Width, GraphicsDevice.Viewport.Height),
            Color.White);
        
        spriteBatch.End();
    }
    
    base.Draw(gameTime);
}
```

### Draw Video in Specific Region

```csharp
// Draw video in a specific rectangle
Rectangle videoRegion = new Rectangle(100, 100, 640, 480);

spriteBatch.Begin();
if (video.CurrentTexture != null)
{
    spriteBatch.Draw(video.CurrentTexture, videoRegion, Color.White);
}
spriteBatch.End();
```

### In-Game Screen/Monitor

```csharp
// Render video on a 3D object (like a TV screen in game)
public void RenderVideoOnScreen(BasicEffect effect, Matrix worldMatrix)
{
    if (video.CurrentTexture != null)
    {
        effect.Texture = video.CurrentTexture;
        effect.TextureEnabled = true;
        effect.World = worldMatrix;
        
        // Draw your screen quad/mesh
        DrawScreenQuad(effect);
    }
}
```

## Playlist Management

### Create Playlist

```csharp
// Create playlist from video IDs
video.CreatePlaylist("intro", "gameplay_tutorial", "outro");

// Play the playlist
video.PlayPlaylist();

// Play shuffled
video.PlayPlaylist(shuffle: true);
```

### Manual Playlist Control

```csharp
// Add videos to playlist individually
video.AddToPlaylist("video1", loop: false);
video.AddToPlaylist("video2", loop: false);
video.AddToPlaylist("video3", loop: true);

// Navigate playlist
video.PlayNextInPlaylist();
video.PlayPreviousInPlaylist();

// Stop playlist
video.StopPlaylist();
```

## Subtitles

### Load Subtitles from SRT File

```csharp
// Read SRT file
string srtContent = File.ReadAllText("Content/Subtitles/intro.srt");

// Load subtitles for a video
video.LoadSubtitlesFromSRT("intro", srtContent);
```

### SRT File Format Example

```
1
00:00:01,000 --> 00:00:04,000
Welcome to the game!

2
00:00:05,000 --> 00:00:08,000
This is a tutorial cutscene.

3
00:00:09,000 --> 00:00:12,000
Follow the instructions carefully.
```

### Load Subtitles Programmatically

```csharp
var subtitles = new List<Subtitle>
{
    new Subtitle 
    { 
        StartTime = TimeSpan.FromSeconds(1), 
        EndTime = TimeSpan.FromSeconds(4),
        Text = "Welcome to the game!"
    },
    new Subtitle 
    { 
        StartTime = TimeSpan.FromSeconds(5), 
        EndTime = TimeSpan.FromSeconds(8),
        Text = "This is a tutorial cutscene."
    }
};

video.LoadSubtitles("intro", subtitles);
```

### Display Subtitles

```csharp
// In your Draw method
protected override void Draw(GameTime gameTime)
{
    // Get current subtitle from shared data
    var currentSubtitle = context.GetSharedData<string>("CurrentSubtitle");
    
    if (!string.IsNullOrEmpty(currentSubtitle))
    {
        // Draw subtitle at bottom of screen
        spriteBatch.Begin();
        
        Vector2 textSize = font.MeasureString(currentSubtitle);
        Vector2 position = new Vector2(
            (GraphicsDevice.Viewport.Width - textSize.X) / 2,
            GraphicsDevice.Viewport.Height - 100
        );
        
        // Draw shadow
        spriteBatch.DrawString(font, currentSubtitle, position + new Vector2(2, 2), Color.Black);
        // Draw text
        spriteBatch.DrawString(font, currentSubtitle, position, Color.White);
        
        spriteBatch.End();
    }
}
```

## Video Information

### Get Video Details

```csharp
var info = video.GetVideoInfo("intro");

if (info != null)
{
    Console.WriteLine($"Video: {info.Id}");
    Console.WriteLine($"Duration: {info.Duration}");
    Console.WriteLine($"Resolution: {info.Width}x{info.Height}");
    Console.WriteLine($"FPS: {info.FramesPerSecond}");
}
```

### Playback Progress

```csharp
// Get current position
TimeSpan currentPos = video.CurrentPosition;

// Get total duration
TimeSpan duration = video.VideoDuration;

// Get progress percentage (0.0 to 1.0)
float progress = video.ProgressPercentage;

// Display progress bar
Console.WriteLine($"Progress: {progress * 100:F1}%");
Console.WriteLine($"Time: {currentPos} / {duration}");
```

## Volume Control

```csharp
// Set video volume (0.0 to 1.0)
video.SetVideoVolume(0.8f);

// Get current volume
float volume = video.VideoVolume;

// Mute video
video.SetVideoVolume(0f);

// Restore volume
video.SetVideoVolume(1f);
```

## Event System

### Play Video via Events

```csharp
// Play video through event
var playEvent = new PluginEvent("PlayVideo", "game");
playEvent.SetData("VideoId", "cutscene1");
playEvent.SetData("Loop", false);
context.BroadcastEvent(playEvent);

// Pause via event
var pauseEvent = new PluginEvent("PauseVideo", "game");
context.BroadcastEvent(pauseEvent);

// Resume via event
var resumeEvent = new PluginEvent("ResumeVideo", "game");
context.BroadcastEvent(resumeEvent);

// Stop via event
var stopEvent = new PluginEvent("StopVideo", "game");
context.BroadcastEvent(stopEvent);
```

### Listen for Video Finished

```csharp
// Subscribe to video finished events
context.Subscribe(evt =>
{
    if (evt.EventType == "VideoFinished")
    {
        var videoId = evt.GetData<string>("VideoId");
        Console.WriteLine($"Video '{videoId}' finished playing");
        
        // Trigger next action
        OnVideoComplete(videoId);
    }
});
```

## Complete Game Example

```csharp
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Media;
using Mono3DGameEngine.Plugins;
using Mono3DGameEngine.Plugins.Examples;

public class VideoGameDemo : Game
{
    private GraphicsDeviceManager graphics;
    private SpriteBatch spriteBatch;
    private SpriteFont subtitleFont;
    private PluginManager pluginManager;
    private VideoPlayerPlugin videoPlayer;
    private PluginContext context;
    
    private enum GameState
    {
        IntroVideo,
        MainMenu,
        Gameplay,
        CutsceneVideo,
        CreditsVideo
    }
    
    private GameState currentState = GameState.IntroVideo;
    
    protected override void Initialize()
    {
        base.Initialize();
        
        // Setup plugin system
        pluginManager = new PluginManager();
        pluginManager.LoadPlugin(typeof(VideoPlayerPlugin));
        pluginManager.InitializePlugins();
        
        var plugin = pluginManager.GetPlugin("video-player");
        videoPlayer = plugin.Instance as VideoPlayerPlugin;
        
        // Create context for shared data
        context = new PluginContext();
        context.SetSharedData("GraphicsDevice", GraphicsDevice);
    }
    
    protected override void LoadContent()
    {
        spriteBatch = new SpriteBatch(GraphicsDevice);
        subtitleFont = Content.Load<SpriteFont>("Fonts/SubtitleFont");
        
        // Load videos
        videoPlayer.LoadVideo("intro", Content.Load<Video>("Videos/intro"));
        videoPlayer.LoadVideo("cutscene1", Content.Load<Video>("Videos/cutscene1"));
        videoPlayer.LoadVideo("credits", Content.Load<Video>("Videos/credits"));
        
        // Load subtitles
        string introSubs = File.ReadAllText("Content/Subtitles/intro.srt");
        videoPlayer.LoadSubtitlesFromSRT("intro", introSubs);
        
        // Subscribe to video finished events
        context.Subscribe(OnVideoEvent);
        
        // Start with intro video
        videoPlayer.PlayVideo("intro");
    }
    
    private void OnVideoEvent(PluginEvent evt)
    {
        if (evt.EventType == "VideoFinished")
        {
            var videoId = evt.GetData<string>("VideoId");
            
            switch (videoId)
            {
                case "intro":
                    currentState = GameState.MainMenu;
                    break;
                    
                case "cutscene1":
                    currentState = GameState.Gameplay;
                    break;
                    
                case "credits":
                    // Return to main menu or exit
                    currentState = GameState.MainMenu;
                    break;
            }
        }
    }
    
    protected override void Update(GameTime gameTime)
    {
        float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
        
        // Update plugins
        pluginManager.UpdatePlugins(deltaTime);
        
        // Handle input based on state
        HandleInput();
        
        base.Update(gameTime);
    }
    
    private void HandleInput()
    {
        var keyboard = Keyboard.GetState();
        
        switch (currentState)
        {
            case GameState.IntroVideo:
                // Skip intro with Escape
                if (keyboard.IsKeyDown(Keys.Escape))
                {
                    videoPlayer.StopVideo();
                    currentState = GameState.MainMenu;
                }
                // Pause/Resume with Space
                if (keyboard.IsKeyDown(Keys.Space))
                {
                    if (videoPlayer.IsPlaying)
                        videoPlayer.PauseVideo();
                    else if (videoPlayer.IsPaused)
                        videoPlayer.ResumeVideo();
                }
                break;
                
            case GameState.MainMenu:
                // Start game
                if (keyboard.IsKeyDown(Keys.Enter))
                {
                    currentState = GameState.Gameplay;
                }
                // Show credits
                if (keyboard.IsKeyDown(Keys.C))
                {
                    videoPlayer.PlayVideo("credits");
                    currentState = GameState.CreditsVideo;
                }
                break;
                
            case GameState.Gameplay:
                // Trigger cutscene
                if (keyboard.IsKeyDown(Keys.F1))
                {
                    videoPlayer.PlayVideo("cutscene1");
                    currentState = GameState.CutsceneVideo;
                }
                break;
        }
    }
    
    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.Black);
        
        switch (currentState)
        {
            case GameState.IntroVideo:
            case GameState.CutsceneVideo:
            case GameState.CreditsVideo:
                DrawVideo();
                DrawSubtitles();
                DrawVideoControls();
                break;
                
            case GameState.MainMenu:
                DrawMainMenu();
                break;
                
            case GameState.Gameplay:
                DrawGameplay();
                break;
        }
        
        base.Draw(gameTime);
    }
    
    private void DrawVideo()
    {
        var texture = videoPlayer.CurrentTexture;
        if (texture != null)
        {
            spriteBatch.Begin();
            
            // Draw video fullscreen (letterboxed if needed)
            var viewport = GraphicsDevice.Viewport;
            float videoAspect = (float)texture.Width / texture.Height;
            float screenAspect = (float)viewport.Width / viewport.Height;
            
            Rectangle destRect;
            if (videoAspect > screenAspect)
            {
                // Letterbox top/bottom
                int height = (int)(viewport.Width / videoAspect);
                int y = (viewport.Height - height) / 2;
                destRect = new Rectangle(0, y, viewport.Width, height);
            }
            else
            {
                // Letterbox left/right
                int width = (int)(viewport.Height * videoAspect);
                int x = (viewport.Width - width) / 2;
                destRect = new Rectangle(x, 0, width, viewport.Height);
            }
            
            spriteBatch.Draw(texture, destRect, Color.White);
            spriteBatch.End();
        }
    }
    
    private void DrawSubtitles()
    {
        var subtitle = context.GetSharedData<string>("CurrentSubtitle");
        if (!string.IsNullOrEmpty(subtitle))
        {
            spriteBatch.Begin();
            
            Vector2 textSize = subtitleFont.MeasureString(subtitle);
            Vector2 position = new Vector2(
                (GraphicsDevice.Viewport.Width - textSize.X) / 2,
                GraphicsDevice.Viewport.Height - 100
            );
            
            // Background box
            Rectangle bgRect = new Rectangle(
                (int)position.X - 10,
                (int)position.Y - 5,
                (int)textSize.X + 20,
                (int)textSize.Y + 10
            );
            spriteBatch.Draw(CreatePixelTexture(Color.Black * 0.7f), bgRect, Color.White);
            
            // Text
            spriteBatch.DrawString(subtitleFont, subtitle, position, Color.White);
            
            spriteBatch.End();
        }
    }
    
    private void DrawVideoControls()
    {
        spriteBatch.Begin();
        
        // Show progress bar
        float progress = videoPlayer.ProgressPercentage;
        int barWidth = 400;
        int barHeight = 10;
        int barX = (GraphicsDevice.Viewport.Width - barWidth) / 2;
        int barY = GraphicsDevice.Viewport.Height - 50;
        
        // Background
        Rectangle bgRect = new Rectangle(barX, barY, barWidth, barHeight);
        spriteBatch.Draw(CreatePixelTexture(Color.Gray), bgRect, Color.White);
        
        // Progress
        Rectangle progressRect = new Rectangle(barX, barY, (int)(barWidth * progress), barHeight);
        spriteBatch.Draw(CreatePixelTexture(Color.Red), progressRect, Color.White);
        
        // Time display
        string timeText = $"{videoPlayer.CurrentPosition:mm\\:ss} / {videoPlayer.VideoDuration:mm\\:ss}";
        Vector2 timeSize = subtitleFont.MeasureString(timeText);
        Vector2 timePos = new Vector2(barX + barWidth - timeSize.X, barY - 25);
        spriteBatch.DrawString(subtitleFont, timeText, timePos, Color.White);
        
        // Controls hint
        string controls = "SPACE: Pause/Resume | ESC: Skip";
        Vector2 controlsPos = new Vector2(10, 10);
        spriteBatch.DrawString(subtitleFont, controls, controlsPos, Color.White);
        
        spriteBatch.End();
    }
    
    private void DrawMainMenu()
    {
        spriteBatch.Begin();
        
        string title = "MAIN MENU";
        Vector2 titleSize = subtitleFont.MeasureString(title);
        Vector2 titlePos = new Vector2(
            (GraphicsDevice.Viewport.Width - titleSize.X) / 2,
            100
        );
        spriteBatch.DrawString(subtitleFont, title, titlePos, Color.White);
        
        string menu = "ENTER: Start Game\nC: Credits\nESC: Exit";
        Vector2 menuPos = new Vector2(100, 200);
        spriteBatch.DrawString(subtitleFont, menu, menuPos, Color.White);
        
        spriteBatch.End();
    }
    
    private void DrawGameplay()
    {
        spriteBatch.Begin();
        
        string text = "Gameplay\nF1: Play Cutscene";
        spriteBatch.DrawString(subtitleFont, text, new Vector2(100, 100), Color.White);
        
        spriteBatch.End();
    }
    
    private Texture2D CreatePixelTexture(Color color)
    {
        var texture = new Texture2D(GraphicsDevice, 1, 1);
        texture.SetData(new[] { color });
        return texture;
    }
}
```

## Advanced Techniques

### Cutscene Manager

```csharp
public class CutsceneManager
{
    private VideoPlayerPlugin videoPlayer;
    private Action onCutsceneComplete;
    
    public void PlayCutscene(string videoId, Action onComplete)
    {
        onCutsceneComplete = onComplete;
        videoPlayer.PlayVideo(videoId);
    }
    
    public void OnVideoFinished(PluginEvent evt)
    {
        if (evt.EventType == "VideoFinished")
        {
            onCutsceneComplete?.Invoke();
            onCutsceneComplete = null;
        }
    }
}
```

### Interactive Video Choices

```csharp
public class InteractiveVideo
{
    private VideoPlayerPlugin videoPlayer;
    private Dictionary<TimeSpan, List<VideoChoice>> choices;
    
    public void Update()
    {
        var currentTime = videoPlayer.CurrentPosition;
        
        if (choices.TryGetValue(currentTime, out var availableChoices))
        {
            videoPlayer.PauseVideo();
            ShowChoices(availableChoices);
        }
    }
    
    private void ShowChoices(List<VideoChoice> choices)
    {
        // Display choice UI
        // Player selects option
        // Play corresponding video branch
    }
}
```

## Settings Management

```csharp
// Save video settings
var settings = videoPlayer.GetSettings();
File.WriteAllText("video_settings.json", JsonSerializer.Serialize(settings));

// Load video settings
var settings = JsonSerializer.Deserialize<VideoSettings>(
    File.ReadAllText("video_settings.json"));
videoPlayer.ApplySettings(settings);
```

## Best Practices

1. **Preload Videos**: Load videos during loading screens
2. **Optimize File Size**: Use appropriate compression for your target platform
3. **Test Formats**: MonoGame supports different video formats on different platforms
4. **Handle Completion**: Always handle video finished events
5. **Provide Skip Option**: Let players skip cutscenes
6. **Volume Control**: Respect player audio settings
7. **Aspect Ratio**: Handle different screen sizes gracefully

## Platform Considerations

### Windows/Desktop
- Supports WMV, MP4 (H.264)
- Best compatibility with WMV

### Mobile
- Android: MP4 (H.264)
- iOS: MP4 (H.264)

### Console
- Check platform-specific video format requirements

## Limitations

MonoGame's VideoPlayer has some limitations:
- **No Seeking**: Can't jump to specific timestamps
- **Limited Format Support**: Platform-dependent
- **No Playback Speed**: Can't change speed
- **No Frame-by-Frame**: Can't step through frames manually

## Summary

The Video Player Plugin provides:
- ✅ Full video playback control
- ✅ Playlist management
- ✅ SRT subtitle support
- ✅ Texture rendering for in-game displays
- ✅ Event-based integration
- ✅ Volume control
- ✅ Progress tracking
- ✅ Settings persistence

Perfect for cutscenes, tutorials, and multimedia content in your game!
