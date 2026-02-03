# Audio Player Plugin - Complete Guide

## Overview

The Audio Player Plugin provides a comprehensive audio system for the Mono3D Game Engine with support for 2D/3D sound effects, music playback, volume control, audio channels, and advanced features like crossfading and distance-based attenuation.

## Features

✅ **2D Sound Effects** - Play sounds with volume, pitch, and pan control  
✅ **3D Positional Audio** - Spatial audio based on listener position  
✅ **Music Playback** - Background music with looping and crossfading  
✅ **Volume Management** - Master, SFX, and Music volume control  
✅ **Audio Channels** - Organize sounds into channels (SFX, Music, Ambient, UI, Voice)  
✅ **Fade In/Out** - Smooth volume transitions  
✅ **Distance Attenuation** - Volume decreases with distance  
✅ **Event System** - Play audio via plugin events  
✅ **Settings Persistence** - Save/load audio preferences  

## Quick Start

```csharp
using Mono3DGameEngine.Plugins;
using Mono3DGameEngine.Plugins.Examples;

// Load the plugin
pluginManager.LoadPlugin(typeof(AudioPlayerPlugin));
pluginManager.InitializePlugins();

// Get the audio player service
var audioPlugin = pluginManager.GetPlugin("audio-player");
var audio = audioPlugin.Instance as AudioPlayerPlugin;
```

## Loading Audio Assets

### Load Sound Effects

```csharp
// Load from content pipeline
SoundEffect footstepSound = Content.Load<SoundEffect>("Sounds/footstep");
SoundEffect explosionSound = Content.Load<SoundEffect>("Sounds/explosion");
SoundEffect gunfireSound = Content.Load<SoundEffect>("Sounds/gunfire");

// Register with audio player
audio.LoadSound("footstep", footstepSound);
audio.LoadSound("explosion", explosionSound);
audio.LoadSound("gunfire", gunfireSound);
```

### Load Music

```csharp
// Load music tracks
Song menuMusic = Content.Load<Song>("Music/menu_theme");
Song gameplayMusic = Content.Load<Song>("Music/gameplay_theme");
Song bossMusic = Content.Load<Song>("Music/boss_battle");

// Register music
audio.LoadMusic("menu", menuMusic);
audio.LoadMusic("gameplay", gameplayMusic);
audio.LoadMusic("boss", bossMusic);
```

## Playing Sounds

### Basic 2D Sound

```csharp
// Play a sound effect at default volume
audio.PlaySound("footstep");

// Play with custom volume (0.0 to 1.0)
audio.PlaySound("explosion", volume: 0.8f);

// Play with pitch variation (-1.0 to 1.0)
audio.PlaySound("gunfire", volume: 1f, pitch: 0.2f);

// Play with pan (-1.0 left, 0.0 center, 1.0 right)
audio.PlaySound("footstep", volume: 1f, pitch: 0f, pan: -0.5f);
```

### Looping Sounds

```csharp
// Create a looping sound (e.g., engine running)
var engineSound = audio.LoopSound("engine", volume: 0.6f);

// Stop the loop later
audio.StopSound(engineSound);
```

### Play Sound on Channel

```csharp
// Play UI sounds on UI channel
audio.PlaySoundOnChannel("button_click", "UI");

// Play ambient sounds on Ambient channel
audio.PlaySoundOnChannel("wind", "Ambient", volume: 0.5f, loop: true);
```

### 3D Positional Audio

```csharp
// Play sound at a 3D position
Vector3 explosionPos = new Vector3(10, 0, 5);
audio.PlaySound3D("explosion", explosionPos);

// Play with velocity (Doppler effect)
Vector3 bulletVelocity = new Vector3(100, 0, 0);
audio.PlaySound3D("bullet_flyby", bulletPos, bulletVelocity);

// Keep reference to update position
var movingSound = audio.PlaySound3D("car_engine", carPosition);

// Update in game loop
audio.UpdateSound3D(movingSound, carPosition, carVelocity);
```

### Distance-Based Volume

```csharp
// Play sound with distance attenuation
audio.PlaySoundAtPosition("explosion", explosionPos, 
    minDistance: 5f,   // Full volume within 5 units
    maxDistance: 100f  // Silent beyond 100 units
);
```

### Random Sound Variation

```csharp
// Play random sound from array (great for footsteps, hits, etc.)
string[] footstepSounds = { "footstep1", "footstep2", "footstep3", "footstep4" };
audio.PlayRandomSound(footstepSounds, volume: 0.5f, pitchVariation: 0.3f);
```

## Music Playback

### Play Music

```csharp
// Play music with looping
audio.PlayMusic("gameplay", loop: true);

// Play music with fade in
audio.PlayMusic("menu", loop: true, fadeIn: true);
```

### Control Music

```csharp
// Pause music
audio.PauseMusic();

// Resume music
audio.ResumeMusic();

// Stop music
audio.StopMusic();

// Stop with fade out
audio.StopMusic(fadeOut: true);
```

### Crossfade Between Tracks

```csharp
// Smoothly transition from one track to another
audio.CrossfadeMusic("boss", fadeTime: 2f);
```

### Check Music State

```csharp
if (audio.IsMusicPlaying)
{
    Console.WriteLine($"Now playing: {audio.CurrentMusic}");
}

if (audio.IsMusicPaused)
{
    Console.WriteLine("Music is paused");
}
```

## Volume Control

### Master Volume

```csharp
// Set master volume (affects all audio)
audio.SetMasterVolume(0.8f);

// Get current master volume
float masterVol = audio.MasterVolume;
```

### Category Volumes

```csharp
// Set SFX volume
audio.SetSFXVolume(0.7f);

// Set music volume
audio.SetMusicVolume(0.6f);

// Get current volumes
float sfxVol = audio.SFXVolume;
float musicVol = audio.MusicVolume;
```

### Channel Volumes

```csharp
// Adjust volume for specific channels
audio.SetChannelVolume("Ambient", 0.5f);
audio.SetChannelVolume("UI", 1.0f);
audio.SetChannelVolume("Voice", 0.9f);
```

## Audio Channels

### Default Channels
- **Master** - Global volume control
- **SFX** - Sound effects
- **Music** - Background music
- **Ambient** - Environmental sounds
- **UI** - User interface sounds
- **Voice** - Dialogue and voiceovers

### Create Custom Channels

```csharp
// Add a new channel
audio.AddChannel("Footsteps", volume: 0.6f);

// Use the channel
audio.PlaySoundOnChannel("footstep1", "Footsteps");

// Adjust channel volume
audio.SetChannelVolume("Footsteps", 0.8f);

// Remove channel
audio.RemoveChannel("Footsteps");
```

## 3D Audio Setup

### Update Listener Position

```csharp
// In your Update method, sync listener with camera
protected override void Update(GameTime gameTime)
{
    // Set listener position (usually camera position)
    context.SetSharedData("ListenerPosition", camera.Position);
    context.SetSharedData("ListenerForward", camera.Forward);
    context.SetSharedData("ListenerUp", camera.Up);
    
    pluginManager.UpdatePlugins(deltaTime);
}
```

### Direct Listener Access

```csharp
// Get listener for advanced control
var listener = audio.Listener;
listener.Position = camera.Position;
listener.Forward = camera.Forward;
listener.Up = camera.Up;
listener.Velocity = camera.Velocity;
```

## Event-Based Audio

### Trigger Audio via Events

```csharp
// Play sound via event
var soundEvent = new PluginEvent("PlaySound", "game");
soundEvent.SetData("SoundId", "explosion");
soundEvent.SetData("Position", new Vector3(10, 0, 5));
context.BroadcastEvent(soundEvent);

// Play music via event
var musicEvent = new PluginEvent("PlayMusic", "game");
musicEvent.SetData("MusicId", "boss");
context.BroadcastEvent(musicEvent);

// Stop music via event
var stopEvent = new PluginEvent("StopMusic", "game");
context.BroadcastEvent(stopEvent);
```

## Enable/Disable Audio

```csharp
// Disable music (stops playback)
audio.SetMusicEnabled(false);

// Enable music
audio.SetMusicEnabled(true);

// Disable all sound effects
audio.SetSFXEnabled(false);

// Enable sound effects
audio.SetSFXEnabled(true);
```

## Settings Management

### Save Audio Settings

```csharp
// Get current settings
var settings = audio.GetSettings();

// Save to file/storage
SaveToFile("audio_settings.json", settings);
```

### Load Audio Settings

```csharp
// Load settings
var settings = LoadFromFile<AudioSettings>("audio_settings.json");

// Apply settings
audio.ApplySettings(settings);
```

### AudioSettings Class

```csharp
public class AudioSettings
{
    public float MasterVolume { get; set; } = 1f;
    public float SFXVolume { get; set; } = 1f;
    public float MusicVolume { get; set; } = 1f;
    public bool MusicEnabled { get; set; } = true;
    public bool SFXEnabled { get; set; } = true;
}
```

## Complete Game Example

```csharp
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Media;
using Mono3DGameEngine.Plugins;
using Mono3DGameEngine.Plugins.Examples;

public class AudioDemoGame : Game
{
    private GraphicsDeviceManager graphics;
    private PluginManager pluginManager;
    private AudioPlayerPlugin audio;
    
    protected override void Initialize()
    {
        base.Initialize();
        
        // Setup plugin system
        pluginManager = new PluginManager();
        pluginManager.LoadPlugin(typeof(AudioPlayerPlugin));
        pluginManager.InitializePlugins();
        
        var audioPlugin = pluginManager.GetPlugin("audio-player");
        audio = audioPlugin.Instance as AudioPlayerPlugin;
    }
    
    protected override void LoadContent()
    {
        // Load sound effects
        audio.LoadSound("footstep", Content.Load<SoundEffect>("Sounds/footstep"));
        audio.LoadSound("jump", Content.Load<SoundEffect>("Sounds/jump"));
        audio.LoadSound("shoot", Content.Load<SoundEffect>("Sounds/shoot"));
        audio.LoadSound("explosion", Content.Load<SoundEffect>("Sounds/explosion"));
        audio.LoadSound("coin", Content.Load<SoundEffect>("Sounds/coin"));
        
        // Load ambient sounds
        audio.LoadSound("wind", Content.Load<SoundEffect>("Ambient/wind"));
        audio.LoadSound("water", Content.Load<SoundEffect>("Ambient/water"));
        
        // Load music
        audio.LoadMusic("menu", Content.Load<Song>("Music/menu"));
        audio.LoadMusic("level1", Content.Load<Song>("Music/level1"));
        audio.LoadMusic("boss", Content.Load<Song>("Music/boss"));
        
        // Start menu music
        audio.PlayMusic("menu", loop: true, fadeIn: true);
    }
    
    protected override void Update(GameTime gameTime)
    {
        float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
        
        // Update listener position from camera
        UpdateAudioListener();
        
        // Update plugins
        pluginManager.UpdatePlugins(deltaTime);
        
        // Game logic
        HandlePlayerInput();
        UpdateGameplay();
        
        base.Update(gameTime);
    }
    
    private void UpdateAudioListener()
    {
        // Assuming you have a camera
        var listener = audio.Listener;
        listener.Position = camera.Position;
        listener.Forward = camera.Forward;
        listener.Up = camera.Up;
    }
    
    private void HandlePlayerInput()
    {
        // Player jumps
        if (jumpPressed)
        {
            audio.PlaySound("jump", volume: 0.8f);
        }
        
        // Player shoots
        if (shootPressed)
        {
            audio.PlaySound("shoot", pitch: Random.Range(-0.1f, 0.1f));
        }
        
        // Player walks
        if (isWalking && !walkSoundPlaying)
        {
            string[] footsteps = { "footstep1", "footstep2", "footstep3" };
            audio.PlayRandomSound(footsteps, volume: 0.5f);
        }
    }
    
    private void UpdateGameplay()
    {
        // Explosion at enemy position
        if (enemyDestroyed)
        {
            audio.PlaySoundAtPosition("explosion", enemyPosition, 
                minDistance: 5f, maxDistance: 50f);
        }
        
        // Collect coin
        if (coinCollected)
        {
            audio.PlaySoundOnChannel("coin", "SFX", volume: 0.7f);
        }
        
        // Start boss battle
        if (bossEncountered && audio.CurrentMusic != "boss")
        {
            audio.CrossfadeMusic("boss", fadeTime: 2f);
        }
    }
    
    // Settings menu
    public void OpenSettingsMenu()
    {
        // Volume sliders
        masterVolumeSlider.Value = audio.MasterVolume;
        sfxVolumeSlider.Value = audio.SFXVolume;
        musicVolumeSlider.Value = audio.MusicVolume;
    }
    
    public void OnMasterVolumeChanged(float value)
    {
        audio.SetMasterVolume(value);
    }
    
    public void OnSFXVolumeChanged(float value)
    {
        audio.SetSFXVolume(value);
    }
    
    public void OnMusicVolumeChanged(float value)
    {
        audio.SetMusicVolume(value);
    }
    
    public void SaveSettings()
    {
        var settings = audio.GetSettings();
        // Save to file
        File.WriteAllText("audio.json", JsonSerializer.Serialize(settings));
    }
}
```

## Advanced Techniques

### Dynamic Music System

```csharp
public class DynamicMusicSystem
{
    private AudioPlayerPlugin audio;
    private float intensity = 0f;
    
    public void Update(float deltaTime)
    {
        // Gradually increase intensity during combat
        if (inCombat)
        {
            intensity = Math.Min(intensity + deltaTime * 0.5f, 1f);
        }
        else
        {
            intensity = Math.Max(intensity - deltaTime * 0.3f, 0f);
        }
        
        // Adjust music based on intensity
        if (intensity > 0.7f && audio.CurrentMusic != "combat_intense")
        {
            audio.CrossfadeMusic("combat_intense", 1f);
        }
        else if (intensity < 0.3f && audio.CurrentMusic != "exploration")
        {
            audio.CrossfadeMusic("exploration", 2f);
        }
    }
}
```

### Audio Pool for Frequent Sounds

```csharp
public class AudioPool
{
    private List<SoundEffectInstance> pool = new List<SoundEffectInstance>();
    private AudioPlayerPlugin audio;
    
    public void PrewarmPool(string soundId, int count)
    {
        for (int i = 0; i < count; i++)
        {
            var instance = audio.PlaySound(soundId, volume: 0f);
            instance.Stop();
            pool.Add(instance);
        }
    }
    
    public void PlayFromPool()
    {
        foreach (var instance in pool)
        {
            if (instance.State == SoundState.Stopped)
            {
                instance.Volume = 1f;
                instance.Play();
                return;
            }
        }
    }
}
```

### Environmental Audio Zones

```csharp
public class AudioZone
{
    public Vector3 Center { get; set; }
    public float Radius { get; set; }
    public string AmbientSound { get; set; }
    private SoundEffectInstance ambientInstance;
    
    public void Update(Vector3 playerPosition, AudioPlayerPlugin audio)
    {
        float distance = Vector3.Distance(playerPosition, Center);
        float volume = 1f - MathHelper.Clamp(distance / Radius, 0f, 1f);
        
        if (volume > 0.1f && ambientInstance == null)
        {
            ambientInstance = audio.LoopSound(AmbientSound, volume);
        }
        else if (volume <= 0.1f && ambientInstance != null)
        {
            audio.StopSound(ambientInstance);
            ambientInstance = null;
        }
        else if (ambientInstance != null)
        {
            ambientInstance.Volume = volume;
        }
    }
}
```

## Performance Tips

1. **Limit Concurrent Sounds**: Don't play too many sounds simultaneously
2. **Use Sound Pools**: Reuse instances for frequently played sounds
3. **Distance Culling**: Don't play very distant 3D sounds
4. **Cleanup**: Let the plugin auto-cleanup stopped sounds
5. **Channel Organization**: Use channels to group and manage sounds efficiently

## Troubleshooting

### Sound Not Playing
- Check if sound is loaded: `audio.LoadSound(id, effect)`
- Verify SFX is enabled: `audio.SetSFXEnabled(true)`
- Check volume levels: master, SFX, and channel volumes

### Music Not Playing
- Verify music is loaded: `audio.LoadMusic(id, song)`
- Check if music is enabled: `audio.SetMusicEnabled(true)`
- Ensure music volume > 0: `audio.SetMusicVolume(0.5f)`

### 3D Audio Not Working
- Update listener position every frame
- Check listener forward/up vectors are normalized
- Verify emitter position is different from listener

## Summary

The Audio Player Plugin provides:
- ✅ Complete 2D and 3D audio system
- ✅ Music playback with crossfading
- ✅ Flexible volume control system
- ✅ Audio channel organization
- ✅ Event-based audio triggering
- ✅ Settings persistence
- ✅ Advanced features (distance attenuation, random sounds, etc.)

Perfect for creating immersive game audio!
