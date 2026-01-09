namespace GameEngine.Core;

/// <summary>
/// Represents time information for a single frame.
/// </summary>
public class GameTime
{
    /// <summary>
    /// Time elapsed since the last frame (in seconds).
    /// </summary>
    public float DeltaTime { get; set; }

    /// <summary>
    /// Total time elapsed since the game started (in seconds).
    /// </summary>
    public float TotalTime { get; set; }

    /// <summary>
    /// The current frame number.
    /// </summary>
    public long FrameCount { get; set; }

    /// <summary>
    /// Fixed timestep for physics updates (in seconds).
    /// </summary>
    public float FixedDeltaTime { get; set; } = 1f / 60f;

    /// <summary>
    /// Time scale multiplier (1.0 = normal, 0.5 = half speed, 2.0 = double speed).
    /// </summary>
    public float TimeScale { get; set; } = 1.0f;

    /// <summary>
    /// Scaled delta time (DeltaTime * TimeScale).
    /// </summary>
    public float ScaledDeltaTime => DeltaTime * TimeScale;

    /// <summary>
    /// Current frames per second.
    /// </summary>
    public float Fps { get; set; }

    /// <summary>
    /// Creates a new GameTime instance.
    /// </summary>
    public GameTime()
    {
    }

    /// <summary>
    /// Creates a new GameTime instance with specified values.
    /// </summary>
    public GameTime(float deltaTime, float totalTime)
    {
        DeltaTime = deltaTime;
        TotalTime = totalTime;
    }
}
