using Mono3DGameEngine.Plugins;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Media;
using System;
using System.Collections.Generic;

namespace Mono3DGameEngine.Plugins.Common
{
    /// <summary>
    /// Audio player plugin for 2D/3D sound effects and music playback.
    /// </summary>
    [Plugin("audio-player", "Audio Player")]
    public class AudioPlayerPlugin : Plugin
    {
        private Dictionary<string, SoundEffect> soundEffects;
        private Dictionary<string, SoundEffectInstance> soundInstances;
        private Dictionary<string, Song> musicTracks;
        private List<AudioChannel> channels;
        private AudioListener listener;
        private float masterVolume = 1f;
        private float sfxVolume = 1f;
        private float musicVolume = 1f;
        private string currentMusic;
        private bool musicEnabled = true;
        private bool sfxEnabled = true;

        protected override PluginMetadata CreateMetadata()
        {
            return new PluginMetadata
            {
                Id = "audio-player",
                Name = "Audio Player",
                Version = new Version(1, 0, 0),
                Author = "Engine Developer",
                Description = "Advanced audio system with 2D/3D sound effects and music playback",
                MinEngineVersion = new Version(1, 0, 0),
                Tags = { "Audio", "Sound", "Music", "SFX" }
            };
        }

        public override void OnLoad(PluginContext context)
        {
            context.LogInfo("Audio Player plugin loading...");
            
            soundEffects = new Dictionary<string, SoundEffect>();
            soundInstances = new Dictionary<string, SoundEffectInstance>();
            musicTracks = new Dictionary<string, Song>();
            channels = new List<AudioChannel>();
            listener = new AudioListener();
            
            // Create default channels
            channels.Add(new AudioChannel("Master", 1f));
            channels.Add(new AudioChannel("SFX", 1f));
            channels.Add(new AudioChannel("Music", 1f));
            channels.Add(new AudioChannel("Ambient", 0.7f));
            channels.Add(new AudioChannel("UI", 0.8f));
            channels.Add(new AudioChannel("Voice", 1f));
            
            context.RegisterService("AudioPlayer", this);
        }

        public override void OnInitialize(PluginContext context)
        {
            context.LogInfo("Audio Player initialized");
            
            // Subscribe to events
            context.Subscribe(OnAudioEvent);
            
            // Load default audio settings
            LoadAudioSettings(context);
        }

        private void LoadAudioSettings(PluginContext context)
        {
            var settings = context.GetSharedData<AudioSettings>("AudioSettings");
            if (settings != null)
            {
                masterVolume = settings.MasterVolume;
                sfxVolume = settings.SFXVolume;
                musicVolume = settings.MusicVolume;
                musicEnabled = settings.MusicEnabled;
                sfxEnabled = settings.SFXEnabled;
            }
        }

        private void OnAudioEvent(PluginEvent evt)
        {
            switch (evt.EventType)
            {
                case "PlaySound":
                    var soundId = evt.GetData<string>("SoundId");
                    var position = evt.GetData<Vector3?>("Position");
                    if (position.HasValue)
                        PlaySound3D(soundId, position.Value);
                    else
                        PlaySound(soundId);
                    break;
                    
                case "PlayMusic":
                    var musicId = evt.GetData<string>("MusicId");
                    PlayMusic(musicId);
                    break;
                    
                case "StopMusic":
                    StopMusic();
                    break;
            }
        }

        public override void OnUpdate(PluginContext context, float deltaTime)
        {
            // Update 3D audio listener position (would come from camera)
            var listenerPos = context.GetSharedData<Vector3?>("ListenerPosition");
            var listenerForward = context.GetSharedData<Vector3?>("ListenerForward");
            var listenerUp = context.GetSharedData<Vector3?>("ListenerUp");
            
            if (listenerPos.HasValue)
                listener.Position = listenerPos.Value;
            if (listenerForward.HasValue)
                listener.Forward = listenerForward.Value;
            if (listenerUp.HasValue)
                listener.Up = listenerUp.Value;
            
            // Clean up finished sound instances
            CleanupFinishedSounds();
            
            // Update music fade effects
            UpdateMusicFade(deltaTime);
        }

        private void CleanupFinishedSounds()
        {
            var toRemove = new List<string>();
            foreach (var kvp in soundInstances)
            {
                if (kvp.Value.State == SoundState.Stopped)
                {
                    kvp.Value.Dispose();
                    toRemove.Add(kvp.Key);
                }
            }
            
            foreach (var key in toRemove)
            {
                soundInstances.Remove(key);
            }
        }

        private float musicFadeTarget = 1f;
        private float musicFadeSpeed = 2f;
        private bool isFading = false;

        private void UpdateMusicFade(float deltaTime)
        {
            if (!isFading) return;
            
            float currentVolume = MediaPlayer.Volume;
            if (Math.Abs(currentVolume - musicFadeTarget) < 0.01f)
            {
                MediaPlayer.Volume = musicFadeTarget;
                isFading = false;
            }
            else
            {
                float direction = Math.Sign(musicFadeTarget - currentVolume);
                MediaPlayer.Volume += direction * musicFadeSpeed * deltaTime;
                MediaPlayer.Volume = MathHelper.Clamp(MediaPlayer.Volume, 0f, 1f);
            }
        }

        // Sound Effect Management
        public void LoadSound(string id, SoundEffect sound)
        {
            soundEffects[id] = sound;
        }

        public void UnloadSound(string id)
        {
            if (soundEffects.ContainsKey(id))
            {
                soundEffects.Remove(id);
            }
        }

        // 2D Sound Playback
        public SoundEffectInstance PlaySound(string id, float volume = 1f, float pitch = 0f, float pan = 0f, bool loop = false)
        {
            if (!sfxEnabled) return null;
            
            if (!soundEffects.TryGetValue(id, out var sound))
                return null;
            
            var instance = sound.CreateInstance();
            instance.Volume = volume * sfxVolume * masterVolume;
            instance.Pitch = pitch;
            instance.Pan = pan;
            instance.IsLooped = loop;
            instance.Play();
            
            string instanceId = $"{id}_{Guid.NewGuid()}";
            soundInstances[instanceId] = instance;
            
            return instance;
        }

        public SoundEffectInstance PlaySoundOnChannel(string id, string channel, float volume = 1f, float pitch = 0f, float pan = 0f, bool loop = false)
        {
            var channelObj = GetChannel(channel);
            float channelVolume = channelObj?.Volume ?? 1f;
            return PlaySound(id, volume * channelVolume, pitch, pan, loop);
        }

        // 3D Sound Playback
        public SoundEffectInstance PlaySound3D(string id, Vector3 position, Vector3 velocity = default, float volume = 1f)
        {
            if (!sfxEnabled) return null;
            
            if (!soundEffects.TryGetValue(id, out var sound))
                return null;
            
            var instance = sound.CreateInstance();
            var emitter = new AudioEmitter
            {
                Position = position,
                Velocity = velocity
            };
            
            instance.Apply3D(listener, emitter);
            instance.Volume = volume * sfxVolume * masterVolume;
            instance.Play();
            
            string instanceId = $"{id}_3D_{Guid.NewGuid()}";
            soundInstances[instanceId] = instance;
            
            return instance;
        }

        public void UpdateSound3D(SoundEffectInstance instance, Vector3 position, Vector3 velocity = default)
        {
            if (instance == null) return;
            
            var emitter = new AudioEmitter
            {
                Position = position,
                Velocity = velocity
            };
            
            instance.Apply3D(listener, emitter);
        }

        // Music Management
        public void LoadMusic(string id, Song song)
        {
            musicTracks[id] = song;
        }

        public void UnloadMusic(string id)
        {
            if (musicTracks.ContainsKey(id))
            {
                if (currentMusic == id)
                    StopMusic();
                musicTracks.Remove(id);
            }
        }

        public void PlayMusic(string id, bool loop = true, bool fadeIn = false)
        {
            if (!musicEnabled) return;
            
            if (!musicTracks.TryGetValue(id, out var song))
                return;
            
            currentMusic = id;
            MediaPlayer.IsRepeating = loop;
            
            if (fadeIn)
            {
                MediaPlayer.Volume = 0f;
                musicFadeTarget = musicVolume * masterVolume;
                musicFadeSpeed = 1f;
                isFading = true;
            }
            else
            {
                MediaPlayer.Volume = musicVolume * masterVolume;
            }
            
            MediaPlayer.Play(song);
        }

        public void StopMusic(bool fadeOut = false)
        {
            if (fadeOut)
            {
                musicFadeTarget = 0f;
                musicFadeSpeed = 1f;
                isFading = true;
                // Would need a callback to actually stop after fade
            }
            else
            {
                MediaPlayer.Stop();
                currentMusic = null;
            }
        }

        public void PauseMusic()
        {
            MediaPlayer.Pause();
        }

        public void ResumeMusic()
        {
            MediaPlayer.Resume();
        }

        // Volume Control
        public void SetMasterVolume(float volume)
        {
            masterVolume = MathHelper.Clamp(volume, 0f, 1f);
            UpdateAllVolumes();
        }

        public void SetSFXVolume(float volume)
        {
            sfxVolume = MathHelper.Clamp(volume, 0f, 1f);
            UpdateSFXVolumes();
        }

        public void SetMusicVolume(float volume)
        {
            musicVolume = MathHelper.Clamp(volume, 0f, 1f);
            if (!isFading)
                MediaPlayer.Volume = musicVolume * masterVolume;
        }

        public void SetChannelVolume(string channel, float volume)
        {
            var ch = GetChannel(channel);
            if (ch != null)
                ch.Volume = MathHelper.Clamp(volume, 0f, 1f);
        }

        private void UpdateAllVolumes()
        {
            UpdateSFXVolumes();
            if (!isFading)
                MediaPlayer.Volume = musicVolume * masterVolume;
        }

        private void UpdateSFXVolumes()
        {
            foreach (var instance in soundInstances.Values)
            {
                // Store original volume ratio and reapply with new master
                float currentRatio = instance.Volume / (sfxVolume * masterVolume);
                instance.Volume = currentRatio * sfxVolume * masterVolume;
            }
        }

        // Channel Management
        public AudioChannel GetChannel(string name)
        {
            return channels.Find(c => c.Name == name);
        }

        public void AddChannel(string name, float volume = 1f)
        {
            if (GetChannel(name) == null)
            {
                channels.Add(new AudioChannel(name, volume));
            }
        }

        public void RemoveChannel(string name)
        {
            channels.RemoveAll(c => c.Name == name);
        }

        // Enable/Disable
        public void SetMusicEnabled(bool enabled)
        {
            musicEnabled = enabled;
            if (!enabled)
                StopMusic();
        }

        public void SetSFXEnabled(bool enabled)
        {
            sfxEnabled = enabled;
            if (!enabled)
                StopAllSounds();
        }

        public void StopAllSounds()
        {
            foreach (var instance in soundInstances.Values)
            {
                instance.Stop();
                instance.Dispose();
            }
            soundInstances.Clear();
        }

        // Getters
        public float MasterVolume => masterVolume;
        public float SFXVolume => sfxVolume;
        public float MusicVolume => musicVolume;
        public bool IsMusicPlaying => MediaPlayer.State == MediaState.Playing;
        public bool IsMusicPaused => MediaPlayer.State == MediaState.Paused;
        public string CurrentMusic => currentMusic;
        public AudioListener Listener => listener;

        // Advanced Features
        public void PlaySoundAtPosition(string id, Vector3 position, float minDistance = 1f, float maxDistance = 100f)
        {
            if (!sfxEnabled) return;
            
            // Calculate distance-based volume
            float distance = Vector3.Distance(position, listener.Position);
            float volumeMultiplier = 1f;
            
            if (distance > minDistance)
            {
                volumeMultiplier = 1f - MathHelper.Clamp((distance - minDistance) / (maxDistance - minDistance), 0f, 1f);
            }
            
            PlaySound3D(id, position, default, volumeMultiplier);
        }

        public void PlayRandomSound(string[] soundIds, float volume = 1f, float pitchVariation = 0.2f)
        {
            if (soundIds.Length == 0) return;
            
            var random = new Random();
            string selectedId = soundIds[random.Next(soundIds.Length)];
            float pitch = (float)(random.NextDouble() * pitchVariation * 2 - pitchVariation);
            
            PlaySound(selectedId, volume, pitch);
        }

        public SoundEffectInstance LoopSound(string id, float volume = 1f)
        {
            return PlaySound(id, volume, 0f, 0f, true);
        }

        public void StopSound(SoundEffectInstance instance)
        {
            if (instance != null)
            {
                instance.Stop();
            }
        }

        public void CrossfadeMusic(string newMusicId, float fadeTime = 2f)
        {
            if (currentMusic != null)
            {
                // Fade out current, then fade in new
                musicFadeTarget = 0f;
                musicFadeSpeed = 1f / fadeTime;
                isFading = true;
                
                // In a real implementation, you'd queue the new track to play after fade
            }
            
            PlayMusic(newMusicId, true, true);
        }

        public override void OnUnload(PluginContext context)
        {
            // Stop all audio
            StopAllSounds();
            StopMusic();
            
            // Dispose all resources
            foreach (var instance in soundInstances.Values)
            {
                instance.Dispose();
            }
            soundInstances.Clear();
            soundEffects.Clear();
            musicTracks.Clear();
            
            context.UnregisterService("AudioPlayer");
            context.LogInfo("Audio Player unloaded");
        }

        // Save/Load Settings
        public AudioSettings GetSettings()
        {
            return new AudioSettings
            {
                MasterVolume = masterVolume,
                SFXVolume = sfxVolume,
                MusicVolume = musicVolume,
                MusicEnabled = musicEnabled,
                SFXEnabled = sfxEnabled
            };
        }

        public void ApplySettings(AudioSettings settings)
        {
            masterVolume = settings.MasterVolume;
            sfxVolume = settings.SFXVolume;
            musicVolume = settings.MusicVolume;
            musicEnabled = settings.MusicEnabled;
            sfxEnabled = settings.SFXEnabled;
            UpdateAllVolumes();
        }
    }

    public class AudioChannel
    {
        public string Name { get; set; }
        public float Volume { get; set; }
        public bool Muted { get; set; }

        public AudioChannel(string name, float volume = 1f)
        {
            Name = name;
            Volume = volume;
            Muted = false;
        }
    }

    public class AudioSettings
    {
        public float MasterVolume { get; set; } = 1f;
        public float SFXVolume { get; set; } = 1f;
        public float MusicVolume { get; set; } = 1f;
        public bool MusicEnabled { get; set; } = true;
        public bool SFXEnabled { get; set; } = true;
    }
}
