using ManagedBass;

namespace GameEngine.Audio;

/// <summary>
/// Audio manager for playing sound effects and music using BASS audio library.
/// </summary>
public class AudioManager : IDisposable
{
    private readonly Dictionary<string, int> _soundSamples = new();
    private readonly Dictionary<string, int> _musicStreams = new();
    private readonly List<int> _activeChannels = new();
    private int _currentMusicStream;
    private string? _currentMusic;
    private bool _isMusicPlaying;
    private bool _disposed;
    private bool _initialized;

    /// <summary>
    /// Master volume (0-1).
    /// </summary>
    public float MasterVolume { get; set; } = 1.0f;

    /// <summary>
    /// Music volume (0-1).
    /// </summary>
    public float MusicVolume { get; set; } = 0.7f;

    /// <summary>
    /// Sound effects volume (0-1).
    /// </summary>
    public float SfxVolume { get; set; } = 1.0f;

    /// <summary>
    /// Whether audio is muted.
    /// </summary>
    public bool IsMuted { get; set; }

    /// <summary>
    /// Whether music is currently playing.
    /// </summary>
    public bool IsMusicPlaying => _isMusicPlaying;

    /// <summary>
    /// Currently playing music track.
    /// </summary>
    public string? CurrentMusic => _currentMusic;

    /// <summary>
    /// Initializes the audio system.
    /// </summary>
    public bool Initialize(int sampleRate = 44100)
    {
        if (_initialized) return true;

        try
        {
            // Initialize BASS with default output device
            if (!Bass.Init(-1, sampleRate, DeviceInitFlags.Default))
            {
                var error = Bass.LastError;
                Console.WriteLine($"BASS initialization failed: {error}");
                return false;
            }

            _initialized = true;
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Audio initialization error: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Loads a sound effect from a file.
    /// </summary>
    public void LoadSound(string id, string filePath)
    {
        if (!_initialized) return;
        if (!File.Exists(filePath)) return;

        try
        {
            // Unload existing sample with same id
            if (_soundSamples.TryGetValue(id, out int existingSample))
            {
                Bass.SampleFree(existingSample);
            }

            // Load as sample for sound effects (can play multiple instances)
            int sample = Bass.SampleLoad(filePath, 0, 0, 16, BassFlags.Default);
            if (sample != 0)
            {
                _soundSamples[id] = sample;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to load sound '{id}': {ex.Message}");
        }
    }

    /// <summary>
    /// Loads a sound effect from bytes.
    /// </summary>
    public void LoadSound(string id, byte[] data)
    {
        if (!_initialized || data == null || data.Length == 0) return;

        try
        {
            if (_soundSamples.TryGetValue(id, out int existingSample))
            {
                Bass.SampleFree(existingSample);
            }

            int sample = Bass.SampleLoad(data, 0, data.Length, 16, BassFlags.Default);
            if (sample != 0)
            {
                _soundSamples[id] = sample;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to load sound '{id}' from bytes: {ex.Message}");
        }
    }

    /// <summary>
    /// Loads a music track from a file.
    /// </summary>
    public void LoadMusic(string id, string filePath)
    {
        if (!_initialized) return;
        if (!File.Exists(filePath)) return;

        try
        {
            if (_musicStreams.TryGetValue(id, out int existingStream))
            {
                Bass.StreamFree(existingStream);
            }

            // Load as stream for music (memory efficient for longer tracks)
            int stream = Bass.CreateStream(filePath, 0, 0, BassFlags.Default);
            if (stream != 0)
            {
                _musicStreams[id] = stream;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to load music '{id}': {ex.Message}");
        }
    }

    /// <summary>
    /// Loads a music track from bytes.
    /// </summary>
    public void LoadMusic(string id, byte[] data)
    {
        if (!_initialized || data == null || data.Length == 0) return;

        try
        {
            if (_musicStreams.TryGetValue(id, out int existingStream))
            {
                Bass.StreamFree(existingStream);
            }

            int stream = Bass.CreateStream(data, 0, data.Length, BassFlags.Default);
            if (stream != 0)
            {
                _musicStreams[id] = stream;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to load music '{id}' from bytes: {ex.Message}");
        }
    }

    /// <summary>
    /// Plays a sound effect.
    /// </summary>
    public void PlaySound(string id, float volume = 1.0f, float pitch = 1.0f)
    {
        if (!_initialized || IsMuted) return;
        if (!_soundSamples.TryGetValue(id, out int sample)) return;

        try
        {
            int channel = Bass.SampleGetChannel(sample);
            if (channel == 0) return;

            float effectiveVolume = volume * SfxVolume * MasterVolume;
            Bass.ChannelSetAttribute(channel, ChannelAttribute.Volume, effectiveVolume);
            
            // Apply pitch shift if needed
            if (Math.Abs(pitch - 1.0f) > 0.01f)
            {
                float frequency = 44100 * pitch;
                Bass.ChannelSetAttribute(channel, ChannelAttribute.Frequency, frequency);
            }

            Bass.ChannelPlay(channel, true);
            _activeChannels.Add(channel);
            
            // Clean up finished channels
            CleanupFinishedChannels();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to play sound '{id}': {ex.Message}");
        }
    }

    /// <summary>
    /// Stops a sound effect.
    /// </summary>
    public void StopSound(string id)
    {
        if (!_initialized) return;
        if (!_soundSamples.TryGetValue(id, out int sample)) return;

        try
        {
            Bass.SampleStop(sample);
        }
        catch { }
    }

    /// <summary>
    /// Plays background music.
    /// </summary>
    public void PlayMusic(string id, bool loop = true, float fadeInDuration = 0)
    {
        if (!_initialized) return;
        if (!_musicStreams.TryGetValue(id, out int stream)) return;

        if (_currentMusic == id && _isMusicPlaying) return;

        try
        {
            StopMusic();

            _currentMusicStream = stream;
            _currentMusic = id;

            float effectiveVolume = MusicVolume * MasterVolume;
            Bass.ChannelSetAttribute(stream, ChannelAttribute.Volume, IsMuted ? 0 : effectiveVolume);
            
            if (loop)
            {
                Bass.ChannelFlags(stream, BassFlags.Loop, BassFlags.Loop);
            }
            else
            {
                Bass.ChannelFlags(stream, BassFlags.Default, BassFlags.Loop);
            }

            // Reset position to beginning
            Bass.ChannelSetPosition(stream, 0);

            if (fadeInDuration > 0)
            {
                Bass.ChannelSetAttribute(stream, ChannelAttribute.Volume, 0);
                Bass.ChannelSlideAttribute(stream, ChannelAttribute.Volume, effectiveVolume, (int)(fadeInDuration * 1000));
            }

            Bass.ChannelPlay(stream, false);
            _isMusicPlaying = true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to play music '{id}': {ex.Message}");
        }
    }

    /// <summary>
    /// Stops the current music.
    /// </summary>
    public void StopMusic(float fadeOutDuration = 0)
    {
        if (!_initialized || _currentMusicStream == 0) return;

        try
        {
            if (fadeOutDuration > 0)
            {
                Bass.ChannelSlideAttribute(_currentMusicStream, ChannelAttribute.Volume, 0, (int)(fadeOutDuration * 1000));
                // Note: In a real implementation, you'd want to stop after fade completes
            }
            
            Bass.ChannelStop(_currentMusicStream);
        }
        catch { }

        _isMusicPlaying = false;
        _currentMusic = null;
        _currentMusicStream = 0;
    }

    /// <summary>
    /// Pauses the current music.
    /// </summary>
    public void PauseMusic()
    {
        if (!_initialized || _currentMusicStream == 0) return;

        try
        {
            Bass.ChannelPause(_currentMusicStream);
            _isMusicPlaying = false;
        }
        catch { }
    }

    /// <summary>
    /// Resumes paused music.
    /// </summary>
    public void ResumeMusic()
    {
        if (!_initialized || _currentMusicStream == 0) return;

        try
        {
            Bass.ChannelPlay(_currentMusicStream, false);
            _isMusicPlaying = true;
        }
        catch { }
    }

    /// <summary>
    /// Updates music volume when settings change.
    /// </summary>
    public void UpdateMusicVolume()
    {
        if (!_initialized || _currentMusicStream == 0) return;

        float effectiveVolume = IsMuted ? 0 : MusicVolume * MasterVolume;
        Bass.ChannelSetAttribute(_currentMusicStream, ChannelAttribute.Volume, effectiveVolume);
    }

    /// <summary>
    /// Checks if a sound is loaded.
    /// </summary>
    public bool HasSound(string id) => _soundSamples.ContainsKey(id);

    /// <summary>
    /// Checks if a music track is loaded.
    /// </summary>
    public bool HasMusic(string id) => _musicStreams.ContainsKey(id);

    /// <summary>
    /// Unloads a sound.
    /// </summary>
    public void UnloadSound(string id)
    {
        if (_soundSamples.TryGetValue(id, out int sample))
        {
            Bass.SampleFree(sample);
            _soundSamples.Remove(id);
        }
    }

    /// <summary>
    /// Unloads a music track.
    /// </summary>
    public void UnloadMusic(string id)
    {
        if (_currentMusic == id)
        {
            StopMusic();
        }
        
        if (_musicStreams.TryGetValue(id, out int stream))
        {
            Bass.StreamFree(stream);
            _musicStreams.Remove(id);
        }
    }

    /// <summary>
    /// Unloads all audio.
    /// </summary>
    public void UnloadAll()
    {
        StopMusic();

        foreach (var sample in _soundSamples.Values)
        {
            Bass.SampleFree(sample);
        }
        _soundSamples.Clear();

        foreach (var stream in _musicStreams.Values)
        {
            Bass.StreamFree(stream);
        }
        _musicStreams.Clear();
        
        _activeChannels.Clear();
    }

    private void CleanupFinishedChannels()
    {
        _activeChannels.RemoveAll(channel => 
            Bass.ChannelIsActive(channel) == PlaybackState.Stopped);
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            UnloadAll();
            
            if (_initialized)
            {
                Bass.Free();
                _initialized = false;
            }
            
            _disposed = true;
        }
        GC.SuppressFinalize(this);
    }
}

/// <summary>
/// Predefined Mario sound effects.
/// </summary>
public static class MarioSounds
{
    public const string Jump = "jump";
    public const string JumpSuper = "jump_super";
    public const string Coin = "coin";
    public const string PowerUp = "powerup";
    public const string PowerUpAppear = "powerup_appear";
    public const string Stomp = "stomp";
    public const string Kick = "kick";
    public const string BrickBreak = "brick_break";
    public const string Bump = "bump";
    public const string Fireball = "fireball";
    public const string FireballHit = "fireball_hit";
    public const string BowserFire = "bowser_fire";
    public const string BowserFall = "bowser_fall";
    public const string Pipe = "pipe";
    public const string Flagpole = "flagpole";
    public const string TimeWarning = "time_warning";
    public const string Death = "death";
    public const string OneUp = "oneup";
    public const string Pause = "pause";
    public const string GameOver = "gameover";
}

/// <summary>
/// Predefined Mario music tracks.
/// </summary>
public static class MarioMusic
{
    public const string Overworld = "overworld";
    public const string OverworldFast = "overworld_fast";
    public const string Underground = "underground";
    public const string UndergroundFast = "underground_fast";
    public const string Underwater = "underwater";
    public const string UnderwaterFast = "underwater_fast";
    public const string Castle = "castle";
    public const string CastleFast = "castle_fast";
    public const string Starman = "starman";
    public const string LevelComplete = "level_complete";
    public const string CastleComplete = "castle_complete";
    public const string GameOver = "gameover";
    public const string Victory = "victory";
}
