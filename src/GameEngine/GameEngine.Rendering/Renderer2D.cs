using SkiaSharp;
using GameEngine.Core;
using GameEngine.Core.ECS;

namespace GameEngine.Rendering;

/// <summary>
/// Sprite effects for rendering.
/// </summary>
[Flags]
public enum SpriteEffects
{
    None = 0,
    FlipHorizontally = 1,
    FlipVertically = 2
}

/// <summary>
/// Component for rendering sprites.
/// </summary>
public class SpriteRenderer : Component
{
    /// <summary>
    /// The sprite to render.
    /// </summary>
    public Sprite? Sprite { get; set; }

    /// <summary>
    /// Tint color applied to the sprite.
    /// </summary>
    public Color Tint { get; set; } = Color.White;

    /// <summary>
    /// Alpha transparency (0-1).
    /// </summary>
    public float Alpha { get; set; } = 1.0f;

    /// <summary>
    /// Sprite effects (flipping).
    /// </summary>
    public SpriteEffects Effects { get; set; } = SpriteEffects.None;

    /// <summary>
    /// Z-order for rendering (higher = on top).
    /// </summary>
    public int ZOrder { get; set; }

    /// <summary>
    /// Whether the sprite is visible.
    /// </summary>
    public bool IsVisible { get; set; } = true;

    /// <summary>
    /// Optional custom origin override (null = use sprite's origin).
    /// </summary>
    public Vector2D? Origin { get; set; }

    /// <summary>
    /// Gets the bounds of the sprite in world space.
    /// </summary>
    public RectangleF GetBounds()
    {
        if (Sprite == null) return RectangleF.Empty;

        var transform = Transform;
        var origin = Origin ?? Sprite.Origin;
        var size = Sprite.Size * transform.WorldScale;

        return new RectangleF(
            transform.WorldPosition.X - size.X * origin.X,
            transform.WorldPosition.Y - size.Y * origin.Y,
            size.X,
            size.Y
        );
    }
}

/// <summary>
/// Renderer for 2D graphics using SkiaSharp.
/// </summary>
public class Renderer2D : IDisposable
{
    private SKCanvas? _canvas;
    private Camera? _camera;
    private readonly SKPaint _spritePaint;
    private readonly SKPaint _shapePaint;
    private readonly SKPaint _textPaint;
    private bool _disposed;
    private readonly Stack<SKMatrix> _transformStack = new();

    /// <summary>
    /// Current camera for rendering.
    /// </summary>
    public Camera? Camera
    {
        get => _camera;
        set => _camera = value;
    }

    public Renderer2D()
    {
        _spritePaint = new SKPaint
        {
            IsAntialias = false,
            FilterQuality = SKFilterQuality.None
        };

        _shapePaint = new SKPaint
        {
            IsAntialias = true
        };

        _textPaint = new SKPaint
        {
            IsAntialias = true,
            Typeface = SKTypeface.Default,
            TextSize = 16
        };
    }

    /// <summary>
    /// Pushes a transform matrix onto the stack.
    /// </summary>
    public void PushTransform(SKMatrix transform)
    {
        if (_canvas == null) return;
        _transformStack.Push(_canvas.TotalMatrix);
        _canvas.SetMatrix(_canvas.TotalMatrix.PreConcat(transform));
    }

    /// <summary>
    /// Pops the last transform matrix from the stack.
    /// </summary>
    public void PopTransform()
    {
        if (_canvas == null || _transformStack.Count == 0) return;
        _canvas.SetMatrix(_transformStack.Pop());
    }

    /// <summary>
    /// Begins a rendering frame.
    /// </summary>
    public void Begin(SKCanvas canvas, Camera? camera = null)
    {
        _canvas = canvas;
        _camera = camera;
        _transformStack.Clear();

        if (_camera != null)
        {
            _canvas.Save();
            _canvas.SetMatrix(_camera.TransformMatrix);
            
            // Apply shake offset
            if (_camera.ShakeOffset != Vector2D.Zero)
            {
                _canvas.Translate(_camera.ShakeOffset.X, _camera.ShakeOffset.Y);
            }
        }
    }

    /// <summary>
    /// Ends the rendering frame.
    /// </summary>
    public void End()
    {
        if (_camera != null && _canvas != null)
        {
            _canvas.Restore();
        }
        _canvas = null;
    }

    /// <summary>
    /// Clears the screen with a color.
    /// </summary>
    public void Clear(Color color)
    {
        _canvas?.Clear(new SKColor(color.R, color.G, color.B, color.A));
    }

    /// <summary>
    /// Draws a sprite at a position.
    /// </summary>
    public void DrawSprite(Sprite sprite, Vector2D position, Color? tint = null, 
        float rotation = 0, Vector2D? scale = null, Vector2D? origin = null, 
        SpriteEffects effects = SpriteEffects.None, float alpha = 1.0f)
    {
        if (_canvas == null || sprite.Texture == null) return;

        var actualScale = scale ?? Vector2D.One;
        var actualOrigin = origin ?? sprite.Origin;
        var actualTint = tint ?? Color.White;

        _spritePaint.Color = new SKColor(actualTint.R, actualTint.G, actualTint.B, 
            (byte)(actualTint.A * alpha));

        _canvas.Save();

        // Transform
        _canvas.Translate(position.X, position.Y);
        if (rotation != 0)
        {
            _canvas.RotateDegrees(rotation * 180f / MathF.PI);
        }
        
        // Apply flip
        float scaleX = actualScale.X;
        float scaleY = actualScale.Y;
        if ((effects & SpriteEffects.FlipHorizontally) != 0) scaleX = -scaleX;
        if ((effects & SpriteEffects.FlipVertically) != 0) scaleY = -scaleY;
        
        if (scaleX != 1 || scaleY != 1)
        {
            _canvas.Scale(scaleX, scaleY);
        }

        // Draw
        var dest = new SKRect(
            -sprite.Width * actualOrigin.X,
            -sprite.Height * actualOrigin.Y,
            sprite.Width * (1 - actualOrigin.X),
            sprite.Height * (1 - actualOrigin.Y)
        );

        var source = new SKRect(
            sprite.SourceRect.Left,
            sprite.SourceRect.Top,
            sprite.SourceRect.Right,
            sprite.SourceRect.Bottom
        );

        _canvas.DrawBitmap(sprite.Texture, source, dest, _spritePaint);
        _canvas.Restore();
    }

    /// <summary>
    /// Draws a sprite renderer component.
    /// </summary>
    public void DrawSpriteRenderer(SpriteRenderer renderer)
    {
        if (!renderer.IsVisible || !renderer.IsEnabled || renderer.Sprite == null) return;

        var transform = renderer.Transform;
        DrawSprite(
            renderer.Sprite,
            transform.WorldPosition,
            renderer.Tint,
            transform.WorldRotation,
            transform.WorldScale,
            renderer.Origin,
            renderer.Effects,
            renderer.Alpha
        );
    }

    /// <summary>
    /// Draws a texture at a position.
    /// </summary>
    public void DrawTexture(SKBitmap texture, Vector2D position, Color? tint = null, float alpha = 1.0f)
    {
        if (_canvas == null) return;

        var actualTint = tint ?? Color.White;
        _spritePaint.Color = new SKColor(actualTint.R, actualTint.G, actualTint.B, 
            (byte)(actualTint.A * alpha));

        _canvas.DrawBitmap(texture, position.X, position.Y, _spritePaint);
    }

    /// <summary>
    /// Draws a filled rectangle.
    /// </summary>
    public void DrawRectangle(RectangleF rect, Color color)
    {
        if (_canvas == null) return;

        _shapePaint.Style = SKPaintStyle.Fill;
        _shapePaint.Color = new SKColor(color.R, color.G, color.B, color.A);
        _canvas.DrawRect(rect.X, rect.Y, rect.Width, rect.Height, _shapePaint);
    }

    /// <summary>
    /// Draws a rectangle with optional fill.
    /// </summary>
    public void DrawRectangle(RectangleF rect, Color color, bool fill, float strokeWidth = 1)
    {
        if (_canvas == null) return;

        _shapePaint.Style = fill ? SKPaintStyle.Fill : SKPaintStyle.Stroke;
        _shapePaint.StrokeWidth = strokeWidth;
        _shapePaint.Color = new SKColor(color.R, color.G, color.B, color.A);
        _canvas.DrawRect(rect.X, rect.Y, rect.Width, rect.Height, _shapePaint);
    }

    /// <summary>
    /// Draws a rectangle outline.
    /// </summary>
    public void DrawRectangleOutline(RectangleF rect, Color color, float strokeWidth = 1)
    {
        if (_canvas == null) return;

        _shapePaint.Style = SKPaintStyle.Stroke;
        _shapePaint.StrokeWidth = strokeWidth;
        _shapePaint.Color = new SKColor(color.R, color.G, color.B, color.A);
        _canvas.DrawRect(rect.X, rect.Y, rect.Width, rect.Height, _shapePaint);
    }

    /// <summary>
    /// Draws a filled circle.
    /// </summary>
    public void DrawCircle(Vector2D center, float radius, Color color)
    {
        if (_canvas == null) return;

        _shapePaint.Style = SKPaintStyle.Fill;
        _shapePaint.Color = new SKColor(color.R, color.G, color.B, color.A);
        _canvas.DrawCircle(center.X, center.Y, radius, _shapePaint);
    }

    /// <summary>
    /// Draws a circle outline.
    /// </summary>
    public void DrawCircleOutline(Vector2D center, float radius, Color color, float strokeWidth = 1)
    {
        if (_canvas == null) return;

        _shapePaint.Style = SKPaintStyle.Stroke;
        _shapePaint.StrokeWidth = strokeWidth;
        _shapePaint.Color = new SKColor(color.R, color.G, color.B, color.A);
        _canvas.DrawCircle(center.X, center.Y, radius, _shapePaint);
    }

    /// <summary>
    /// Draws a line.
    /// </summary>
    public void DrawLine(Vector2D start, Vector2D end, Color color, float strokeWidth = 1)
    {
        if (_canvas == null) return;

        _shapePaint.Style = SKPaintStyle.Stroke;
        _shapePaint.StrokeWidth = strokeWidth;
        _shapePaint.Color = new SKColor(color.R, color.G, color.B, color.A);
        _canvas.DrawLine(start.X, start.Y, end.X, end.Y, _shapePaint);
    }

    /// <summary>
    /// Draws text.
    /// </summary>
    public void DrawText(string text, Vector2D position, Color color, float fontSize = 16, SKTypeface? typeface = null)
    {
        if (_canvas == null) return;

        _textPaint.TextSize = fontSize;
        _textPaint.Color = new SKColor(color.R, color.G, color.B, color.A);
        if (typeface != null)
        {
            _textPaint.Typeface = typeface;
        }

        _canvas.DrawText(text, position.X, position.Y + fontSize, _textPaint);
    }

    /// <summary>
    /// Draws text with a shadow.
    /// </summary>
    public void DrawTextWithShadow(string text, Vector2D position, Color color, Color shadowColor, 
        float fontSize = 16, Vector2D? shadowOffset = null)
    {
        var offset = shadowOffset ?? new Vector2D(1, 1);
        DrawText(text, position + offset, shadowColor, fontSize);
        DrawText(text, position, color, fontSize);
    }

    /// <summary>
    /// Begins screen-space rendering (ignores camera).
    /// </summary>
    public void BeginScreenSpace()
    {
        if (_camera != null && _canvas != null)
        {
            _canvas.Restore();
        }
    }

    /// <summary>
    /// Ends screen-space rendering (restores camera).
    /// </summary>
    public void EndScreenSpace()
    {
        if (_camera != null && _canvas != null)
        {
            _canvas.Save();
            _canvas.SetMatrix(_camera.TransformMatrix);
        }
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _spritePaint.Dispose();
            _shapePaint.Dispose();
            _textPaint.Dispose();
            _disposed = true;
        }
        GC.SuppressFinalize(this);
    }
}
