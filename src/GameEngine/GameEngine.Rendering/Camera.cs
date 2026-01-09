using SkiaSharp;
using GameEngine.Core;

namespace GameEngine.Rendering;

/// <summary>
/// 2D camera for rendering.
/// </summary>
public class Camera
{
    private Vector2D _position;
    private float _zoom = 1.0f;
    private float _rotation;
    private Vector2D _viewportSize;
    private RectangleF? _worldBounds;
    private bool _matrixDirty = true;
    private SKMatrix _transformMatrix;
    private SKMatrix _inverseMatrix;

    /// <summary>
    /// Camera position in world space.
    /// </summary>
    public Vector2D Position
    {
        get => _position;
        set
        {
            if (_position != value)
            {
                _position = value;
                _matrixDirty = true;
            }
        }
    }

    /// <summary>
    /// Zoom level (1.0 = normal, 2.0 = 2x zoom).
    /// </summary>
    public float Zoom
    {
        get => _zoom;
        set
        {
            value = Math.Max(0.1f, Math.Min(10f, value));
            if (_zoom != value)
            {
                _zoom = value;
                _matrixDirty = true;
            }
        }
    }

    /// <summary>
    /// Camera rotation in radians.
    /// </summary>
    public float Rotation
    {
        get => _rotation;
        set
        {
            if (_rotation != value)
            {
                _rotation = value;
                _matrixDirty = true;
            }
        }
    }

    /// <summary>
    /// Viewport size in pixels.
    /// </summary>
    public Vector2D ViewportSize
    {
        get => _viewportSize;
        set
        {
            if (_viewportSize != value)
            {
                _viewportSize = value;
                _matrixDirty = true;
            }
        }
    }

    /// <summary>
    /// Optional bounds to clamp camera position.
    /// </summary>
    public RectangleF? WorldBounds
    {
        get => _worldBounds;
        set => _worldBounds = value;
    }

    /// <summary>
    /// Gets the visible area in world coordinates.
    /// </summary>
    public RectangleF VisibleArea
    {
        get
        {
            float width = _viewportSize.X / _zoom;
            float height = _viewportSize.Y / _zoom;
            return new RectangleF(
                _position.X - width / 2,
                _position.Y - height / 2,
                width,
                height
            );
        }
    }

    /// <summary>
    /// Gets the transformation matrix.
    /// </summary>
    public SKMatrix TransformMatrix
    {
        get
        {
            UpdateMatrix();
            return _transformMatrix;
        }
    }

    /// <summary>
    /// Gets the inverse transformation matrix.
    /// </summary>
    public SKMatrix InverseMatrix
    {
        get
        {
            UpdateMatrix();
            return _inverseMatrix;
        }
    }

    /// <summary>
    /// Target entity to follow.
    /// </summary>
    public Core.ECS.Entity? Target { get; set; }

    /// <summary>
    /// Offset from target position.
    /// </summary>
    public Vector2D FollowOffset { get; set; }

    /// <summary>
    /// Smoothing factor for camera following (0 = instant, 1 = no movement).
    /// </summary>
    public float FollowSmoothness { get; set; } = 0.1f;

    /// <summary>
    /// Deadzone for camera following (camera won't move if target is within this area).
    /// </summary>
    public Vector2D Deadzone { get; set; }

    private void UpdateMatrix()
    {
        if (!_matrixDirty) return;

        // Create transformation: translate to center, scale, rotate, translate to position
        float centerX = _viewportSize.X / 2;
        float centerY = _viewportSize.Y / 2;

        _transformMatrix = SKMatrix.CreateTranslation(-_position.X, -_position.Y);
        _transformMatrix = _transformMatrix.PostConcat(SKMatrix.CreateScale(_zoom, _zoom));
        _transformMatrix = _transformMatrix.PostConcat(SKMatrix.CreateRotationDegrees(_rotation * 180f / MathF.PI));
        _transformMatrix = _transformMatrix.PostConcat(SKMatrix.CreateTranslation(centerX, centerY));

        _transformMatrix.TryInvert(out _inverseMatrix);
        _matrixDirty = false;
    }

    /// <summary>
    /// Converts screen coordinates to world coordinates.
    /// </summary>
    public Vector2D ScreenToWorld(Vector2D screenPos)
    {
        UpdateMatrix();
        var point = _inverseMatrix.MapPoint(new SKPoint(screenPos.X, screenPos.Y));
        return new Vector2D(point.X, point.Y);
    }

    /// <summary>
    /// Converts world coordinates to screen coordinates.
    /// </summary>
    public Vector2D WorldToScreen(Vector2D worldPos)
    {
        UpdateMatrix();
        var point = _transformMatrix.MapPoint(new SKPoint(worldPos.X, worldPos.Y));
        return new Vector2D(point.X, point.Y);
    }

    /// <summary>
    /// Checks if a rectangle is visible in the camera view.
    /// </summary>
    public bool IsVisible(RectangleF worldRect)
    {
        return VisibleArea.Intersects(worldRect);
    }

    /// <summary>
    /// Updates camera following behavior.
    /// </summary>
    public void Update(float deltaTime)
    {
        if (Target == null) return;

        Vector2D targetPosition = Target.Transform.WorldPosition + FollowOffset;

        // Apply deadzone
        Vector2D delta = targetPosition - _position;
        if (MathF.Abs(delta.X) < Deadzone.X)
            delta.X = 0;
        else
            delta.X -= MathF.Sign(delta.X) * Deadzone.X;

        if (MathF.Abs(delta.Y) < Deadzone.Y)
            delta.Y = 0;
        else
            delta.Y -= MathF.Sign(delta.Y) * Deadzone.Y;

        // Smooth follow
        if (FollowSmoothness > 0)
        {
            float t = 1f - MathF.Pow(FollowSmoothness, deltaTime);
            Position = Vector2D.Lerp(_position, _position + delta, t);
        }
        else
        {
            Position = _position + delta;
        }

        // Clamp to bounds
        ClampToBounds();
    }

    /// <summary>
    /// Clamps the camera position to world bounds.
    /// </summary>
    public void ClampToBounds()
    {
        if (_worldBounds == null) return;

        var bounds = _worldBounds.Value;
        var visible = VisibleArea;

        float newX = _position.X;
        float newY = _position.Y;

        // Clamp X
        if (visible.Width >= bounds.Width)
        {
            newX = bounds.X + bounds.Width / 2;
        }
        else
        {
            if (visible.Left < bounds.Left)
                newX = bounds.Left + visible.Width / 2;
            else if (visible.Right > bounds.Right)
                newX = bounds.Right - visible.Width / 2;
        }

        // Clamp Y
        if (visible.Height >= bounds.Height)
        {
            newY = bounds.Y + bounds.Height / 2;
        }
        else
        {
            if (visible.Top < bounds.Top)
                newY = bounds.Top + visible.Height / 2;
            else if (visible.Bottom > bounds.Bottom)
                newY = bounds.Bottom - visible.Height / 2;
        }

        Position = new Vector2D(newX, newY);
    }

    /// <summary>
    /// Instantly moves the camera to a position without smoothing.
    /// </summary>
    public void JumpTo(Vector2D position)
    {
        Position = position;
        ClampToBounds();
    }

    /// <summary>
    /// Shakes the camera with the specified intensity and duration.
    /// </summary>
    public void Shake(float intensity, float duration)
    {
        // Shake is applied as an offset that decreases over time
        _shakeIntensity = intensity;
        _shakeDuration = duration;
        _shakeTimeRemaining = duration;
    }

    private float _shakeIntensity;
    private float _shakeDuration;
    private float _shakeTimeRemaining;
    private Vector2D _shakeOffset;
    private readonly Random _shakeRandom = new();

    /// <summary>
    /// Gets the current shake offset.
    /// </summary>
    public Vector2D ShakeOffset => _shakeOffset;

    /// <summary>
    /// Updates camera shake effect.
    /// </summary>
    public void UpdateShake(float deltaTime)
    {
        if (_shakeTimeRemaining > 0)
        {
            _shakeTimeRemaining -= deltaTime;
            float progress = _shakeTimeRemaining / _shakeDuration;
            float currentIntensity = _shakeIntensity * progress;

            _shakeOffset = new Vector2D(
                (float)(_shakeRandom.NextDouble() * 2 - 1) * currentIntensity,
                (float)(_shakeRandom.NextDouble() * 2 - 1) * currentIntensity
            );
        }
        else
        {
            _shakeOffset = Vector2D.Zero;
        }
    }
}
