using GameEngine.Core;
using GameEngine.Core.ECS;

namespace GameEngine.Rendering;

/// <summary>
/// Animation frame data.
/// </summary>
public class AnimationFrame
{
    /// <summary>
    /// The sprite to display for this frame.
    /// </summary>
    public Sprite? Sprite { get; set; }

    /// <summary>
    /// Duration of this frame in seconds.
    /// </summary>
    public float Duration { get; set; } = 0.1f;

    /// <summary>
    /// Optional offset applied to the sprite position.
    /// </summary>
    public Vector2D Offset { get; set; }

    /// <summary>
    /// Optional event triggered when this frame is reached.
    /// </summary>
    public string? EventName { get; set; }

    public AnimationFrame() { }

    public AnimationFrame(Sprite sprite, float duration = 0.1f)
    {
        Sprite = sprite;
        Duration = duration;
    }
}

/// <summary>
/// Animation clip containing multiple frames.
/// </summary>
public class AnimationClip
{
    private readonly List<AnimationFrame> _frames = new();

    /// <summary>
    /// Name of the animation.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Whether the animation loops.
    /// </summary>
    public bool IsLooping { get; set; } = true;

    /// <summary>
    /// Playback speed multiplier.
    /// </summary>
    public float Speed { get; set; } = 1.0f;

    /// <summary>
    /// All frames in the animation.
    /// </summary>
    public IReadOnlyList<AnimationFrame> Frames => _frames;

    /// <summary>
    /// Total duration of the animation in seconds.
    /// </summary>
    public float TotalDuration
    {
        get
        {
            float total = 0;
            foreach (var frame in _frames)
            {
                total += frame.Duration;
            }
            return total;
        }
    }

    /// <summary>
    /// Number of frames in the animation.
    /// </summary>
    public int FrameCount => _frames.Count;

    /// <summary>
    /// Event raised when an animation event is triggered.
    /// </summary>
    public event Action<string>? AnimationEvent;

    /// <summary>
    /// Event raised when the animation completes (non-looping).
    /// </summary>
    public event Action? Completed;

    /// <summary>
    /// Adds a frame to the animation.
    /// </summary>
    public AnimationClip AddFrame(AnimationFrame frame)
    {
        _frames.Add(frame);
        return this;
    }

    /// <summary>
    /// Adds a frame to the animation.
    /// </summary>
    public AnimationClip AddFrame(Sprite sprite, float duration = 0.1f)
    {
        _frames.Add(new AnimationFrame(sprite, duration));
        return this;
    }

    /// <summary>
    /// Adds multiple frames with the same duration.
    /// </summary>
    public AnimationClip AddFrames(IEnumerable<Sprite> sprites, float duration = 0.1f)
    {
        foreach (var sprite in sprites)
        {
            AddFrame(sprite, duration);
        }
        return this;
    }

    /// <summary>
    /// Gets the frame at the specified time.
    /// </summary>
    public AnimationFrame? GetFrameAtTime(float time)
    {
        if (_frames.Count == 0) return null;

        float totalDuration = TotalDuration;
        if (totalDuration == 0) return _frames[0];

        if (IsLooping)
        {
            time %= totalDuration;
            if (time < 0) time += totalDuration;
        }
        else
        {
            time = Math.Clamp(time, 0, totalDuration);
        }

        float elapsed = 0;
        foreach (var frame in _frames)
        {
            elapsed += frame.Duration;
            if (time < elapsed)
            {
                return frame;
            }
        }

        return _frames[^1];
    }

    /// <summary>
    /// Gets the frame index at the specified time.
    /// </summary>
    public int GetFrameIndexAtTime(float time)
    {
        if (_frames.Count == 0) return -1;

        float totalDuration = TotalDuration;
        if (totalDuration == 0) return 0;

        if (IsLooping)
        {
            time %= totalDuration;
            if (time < 0) time += totalDuration;
        }
        else
        {
            time = Math.Clamp(time, 0, totalDuration);
        }

        float elapsed = 0;
        for (int i = 0; i < _frames.Count; i++)
        {
            elapsed += _frames[i].Duration;
            if (time < elapsed)
            {
                return i;
            }
        }

        return _frames.Count - 1;
    }

    internal void RaiseAnimationEvent(string eventName)
    {
        AnimationEvent?.Invoke(eventName);
    }

    internal void RaiseCompleted()
    {
        Completed?.Invoke();
    }
}

/// <summary>
/// Animator component for playing animations.
/// </summary>
public class Animator : Component
{
    private readonly Dictionary<string, AnimationClip> _clips = new();
    private AnimationClip? _currentClip;
    private float _time;
    private bool _isPlaying = true;
    private int _lastFrameIndex = -1;
    private Sprite? _currentSprite;

    /// <summary>
    /// Currently playing animation clip.
    /// </summary>
    public AnimationClip? CurrentClip => _currentClip;

    /// <summary>
    /// Current animation time in seconds.
    /// </summary>
    public float Time => _time;

    /// <summary>
    /// Whether the animation is currently playing.
    /// </summary>
    public bool IsPlaying
    {
        get => _isPlaying;
        set => _isPlaying = value;
    }

    /// <summary>
    /// Playback speed multiplier.
    /// </summary>
    public float Speed { get; set; } = 1.0f;

    /// <summary>
    /// Current sprite being displayed.
    /// </summary>
    public Sprite? CurrentSprite => _currentSprite;

    /// <summary>
    /// Current frame index.
    /// </summary>
    public int CurrentFrameIndex => _lastFrameIndex;

    /// <summary>
    /// Whether animation is flipped horizontally.
    /// </summary>
    public bool FlipX { get; set; }

    /// <summary>
    /// Whether animation is flipped vertically.
    /// </summary>
    public bool FlipY { get; set; }

    /// <summary>
    /// Event raised when animation completes.
    /// </summary>
    public event Action<string>? AnimationCompleted;

    /// <summary>
    /// Event raised when animation event is triggered.
    /// </summary>
    public event Action<string>? AnimationEvent;

    /// <summary>
    /// Adds an animation clip.
    /// </summary>
    public void AddClip(AnimationClip clip)
    {
        _clips[clip.Name] = clip;
    }

    /// <summary>
    /// Gets an animation clip by name.
    /// </summary>
    public AnimationClip? GetClip(string name)
    {
        _clips.TryGetValue(name, out var clip);
        return clip;
    }

    /// <summary>
    /// Checks if an animation clip exists.
    /// </summary>
    public bool HasClip(string name)
    {
        return _clips.ContainsKey(name);
    }

    /// <summary>
    /// Plays an animation by name.
    /// </summary>
    public void Play(string name, bool restart = false)
    {
        if (!_clips.TryGetValue(name, out var clip))
        {
            return;
        }

        if (_currentClip == clip && !restart)
        {
            _isPlaying = true;
            return;
        }

        _currentClip = clip;
        _time = 0;
        _isPlaying = true;
        _lastFrameIndex = -1;
        UpdateCurrentSprite();
    }

    /// <summary>
    /// Plays an animation clip directly.
    /// </summary>
    public void Play(AnimationClip clip, bool restart = false)
    {
        if (_currentClip == clip && !restart)
        {
            _isPlaying = true;
            return;
        }

        _currentClip = clip;
        _time = 0;
        _isPlaying = true;
        _lastFrameIndex = -1;
        UpdateCurrentSprite();
    }

    /// <summary>
    /// Stops the current animation.
    /// </summary>
    public void Stop()
    {
        _isPlaying = false;
    }

    /// <summary>
    /// Pauses the current animation.
    /// </summary>
    public void Pause()
    {
        _isPlaying = false;
    }

    /// <summary>
    /// Resumes a paused animation.
    /// </summary>
    public void Resume()
    {
        _isPlaying = true;
    }

    /// <summary>
    /// Sets the animation to a specific frame.
    /// </summary>
    public void SetFrame(int frameIndex)
    {
        if (_currentClip == null) return;

        float time = 0;
        for (int i = 0; i < frameIndex && i < _currentClip.FrameCount; i++)
        {
            time += _currentClip.Frames[i].Duration;
        }
        _time = time;
        UpdateCurrentSprite();
    }

    public override void Update(GameTime gameTime)
    {
        if (!_isPlaying || _currentClip == null) return;

        float effectiveSpeed = Speed * _currentClip.Speed;
        _time += gameTime.DeltaTime * effectiveSpeed;

        // Check for completion
        float totalDuration = _currentClip.TotalDuration;
        if (!_currentClip.IsLooping && _time >= totalDuration)
        {
            _time = totalDuration;
            _isPlaying = false;
            AnimationCompleted?.Invoke(_currentClip.Name);
            _currentClip.RaiseCompleted();
        }

        UpdateCurrentSprite();
    }

    private void UpdateCurrentSprite()
    {
        if (_currentClip == null)
        {
            _currentSprite = null;
            return;
        }

        int frameIndex = _currentClip.GetFrameIndexAtTime(_time);
        if (frameIndex != _lastFrameIndex)
        {
            _lastFrameIndex = frameIndex;
            var frame = _currentClip.Frames[frameIndex];
            _currentSprite = frame.Sprite;

            // Trigger frame event
            if (!string.IsNullOrEmpty(frame.EventName))
            {
                AnimationEvent?.Invoke(frame.EventName);
                _currentClip.RaiseAnimationEvent(frame.EventName);
            }
        }
    }

    /// <summary>
    /// Gets all registered animation names.
    /// </summary>
    public IEnumerable<string> GetClipNames()
    {
        return _clips.Keys;
    }
}
