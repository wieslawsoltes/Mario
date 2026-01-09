using SkiaSharp;
using GameEngine.Core;

namespace GameEngine.Rendering;

/// <summary>
/// Represents a sprite region within a texture atlas.
/// </summary>
public class Sprite
{
    /// <summary>
    /// Name/identifier of the sprite.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Source texture/atlas.
    /// </summary>
    public SKBitmap? Texture { get; set; }

    /// <summary>
    /// Source rectangle within the texture.
    /// </summary>
    public SKRectI SourceRect { get; set; }

    /// <summary>
    /// Origin point for rotation/scaling (normalized 0-1).
    /// </summary>
    public Vector2D Origin { get; set; } = new(0.5f, 0.5f);

    /// <summary>
    /// Pixel origin point (calculated from Origin and SourceRect).
    /// </summary>
    public Vector2D PixelOrigin => new(
        SourceRect.Width * Origin.X,
        SourceRect.Height * Origin.Y
    );

    /// <summary>
    /// Width of the sprite in pixels.
    /// </summary>
    public int Width => SourceRect.Width;

    /// <summary>
    /// Height of the sprite in pixels.
    /// </summary>
    public int Height => SourceRect.Height;

    /// <summary>
    /// Size of the sprite.
    /// </summary>
    public Vector2D Size => new(SourceRect.Width, SourceRect.Height);

    /// <summary>
    /// Creates a sprite from a full texture.
    /// </summary>
    public static Sprite FromTexture(SKBitmap texture, string name = "")
    {
        return new Sprite
        {
            Name = name,
            Texture = texture,
            SourceRect = new SKRectI(0, 0, texture.Width, texture.Height)
        };
    }

    /// <summary>
    /// Creates a sprite from a region of a texture.
    /// </summary>
    public static Sprite FromRegion(SKBitmap texture, SKRectI sourceRect, string name = "")
    {
        return new Sprite
        {
            Name = name,
            Texture = texture,
            SourceRect = sourceRect
        };
    }

    /// <summary>
    /// Creates a sprite from a region of a texture.
    /// </summary>
    public static Sprite FromRegion(SKBitmap texture, int x, int y, int width, int height, string name = "")
    {
        return FromRegion(texture, new SKRectI(x, y, x + width, y + height), name);
    }
}

/// <summary>
/// Texture atlas containing multiple sprites.
/// </summary>
public class TextureAtlas : IDisposable
{
    private SKBitmap? _texture;
    private readonly Dictionary<string, Sprite> _sprites = new();
    private bool _disposed;

    /// <summary>
    /// The atlas texture.
    /// </summary>
    public SKBitmap? Texture
    {
        get => _texture;
        set => _texture = value;
    }

    /// <summary>
    /// All sprites in the atlas.
    /// </summary>
    public IReadOnlyDictionary<string, Sprite> Sprites => _sprites;

    /// <summary>
    /// Gets a sprite by name.
    /// </summary>
    public Sprite? GetSprite(string name)
    {
        _sprites.TryGetValue(name, out var sprite);
        return sprite;
    }

    /// <summary>
    /// Gets a sprite by name or throws if not found.
    /// </summary>
    public Sprite GetSpriteRequired(string name)
    {
        if (!_sprites.TryGetValue(name, out var sprite))
        {
            throw new KeyNotFoundException($"Sprite '{name}' not found in atlas.");
        }
        return sprite;
    }

    /// <summary>
    /// Adds a sprite region to the atlas.
    /// </summary>
    public void AddSprite(string name, int x, int y, int width, int height)
    {
        if (_texture == null)
        {
            throw new InvalidOperationException("Texture must be set before adding sprites.");
        }

        var sprite = Sprite.FromRegion(_texture, x, y, width, height, name);
        _sprites[name] = sprite;
    }

    /// <summary>
    /// Adds a sprite region with a custom origin.
    /// </summary>
    public void AddSprite(string name, int x, int y, int width, int height, Vector2D origin)
    {
        if (_texture == null)
        {
            throw new InvalidOperationException("Texture must be set before adding sprites.");
        }

        var sprite = Sprite.FromRegion(_texture, x, y, width, height, name);
        sprite.Origin = origin;
        _sprites[name] = sprite;
    }

    /// <summary>
    /// Creates sprites from a grid layout.
    /// </summary>
    public void CreateFromGrid(int tileWidth, int tileHeight, string prefix = "tile_", int startIndex = 0)
    {
        if (_texture == null)
        {
            throw new InvalidOperationException("Texture must be set before creating sprites.");
        }

        int cols = _texture.Width / tileWidth;
        int rows = _texture.Height / tileHeight;
        int index = startIndex;

        for (int row = 0; row < rows; row++)
        {
            for (int col = 0; col < cols; col++)
            {
                string name = $"{prefix}{index}";
                AddSprite(name, col * tileWidth, row * tileHeight, tileWidth, tileHeight);
                index++;
            }
        }
    }

    /// <summary>
    /// Checks if a sprite exists.
    /// </summary>
    public bool HasSprite(string name)
    {
        return _sprites.ContainsKey(name);
    }

    /// <summary>
    /// Removes a sprite from the atlas.
    /// </summary>
    public bool RemoveSprite(string name)
    {
        return _sprites.Remove(name);
    }

    /// <summary>
    /// Clears all sprites from the atlas.
    /// </summary>
    public void Clear()
    {
        _sprites.Clear();
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _texture?.Dispose();
            _texture = null;
            _sprites.Clear();
            _disposed = true;
        }
        GC.SuppressFinalize(this);
    }
}
