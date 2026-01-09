using SkiaSharp;
using GameEngine.Core;

namespace GameEngine.Rendering;

/// <summary>
/// A tile set containing tile definitions.
/// </summary>
public class TileSet : IDisposable
{
    private SKBitmap? _texture;
    private readonly Dictionary<int, TileDefinition> _tiles = new();
    private bool _disposed;

    /// <summary>
    /// The tile set texture.
    /// </summary>
    public SKBitmap? Texture
    {
        get => _texture;
        set => _texture = value;
    }

    /// <summary>
    /// Width of each tile in pixels.
    /// </summary>
    public int TileWidth { get; set; } = 16;

    /// <summary>
    /// Height of each tile in pixels.
    /// </summary>
    public int TileHeight { get; set; } = 16;

    /// <summary>
    /// Number of columns in the tile set.
    /// </summary>
    public int Columns => _texture?.Width / TileWidth ?? 0;

    /// <summary>
    /// Number of rows in the tile set.
    /// </summary>
    public int Rows => _texture?.Height / TileHeight ?? 0;

    /// <summary>
    /// All tile definitions.
    /// </summary>
    public IReadOnlyDictionary<int, TileDefinition> Tiles => _tiles;

    /// <summary>
    /// Gets the source rectangle for a tile ID.
    /// </summary>
    public SKRectI GetTileSourceRect(int tileId)
    {
        if (tileId < 0) return SKRectI.Empty;

        int col = tileId % Columns;
        int row = tileId / Columns;

        return new SKRectI(
            col * TileWidth,
            row * TileHeight,
            (col + 1) * TileWidth,
            (row + 1) * TileHeight
        );
    }

    /// <summary>
    /// Gets or creates a tile definition.
    /// </summary>
    public TileDefinition GetOrCreateTile(int tileId)
    {
        if (!_tiles.TryGetValue(tileId, out var tile))
        {
            tile = new TileDefinition { Id = tileId };
            _tiles[tileId] = tile;
        }
        return tile;
    }

    /// <summary>
    /// Sets tile properties.
    /// </summary>
    public void SetTileProperties(int tileId, bool isSolid, TileCollisionType collisionType = TileCollisionType.Full)
    {
        var tile = GetOrCreateTile(tileId);
        tile.IsSolid = isSolid;
        tile.CollisionType = collisionType;
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _texture?.Dispose();
            _texture = null;
            _disposed = true;
        }
        GC.SuppressFinalize(this);
    }
}

/// <summary>
/// Definition for a single tile type.
/// </summary>
public class TileDefinition
{
    /// <summary>
    /// Tile ID.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Whether the tile blocks movement.
    /// </summary>
    public bool IsSolid { get; set; }

    /// <summary>
    /// Type of collision for this tile.
    /// </summary>
    public TileCollisionType CollisionType { get; set; } = TileCollisionType.Full;

    /// <summary>
    /// Whether this tile is a platform (passable from below).
    /// </summary>
    public bool IsPlatform { get; set; }

    /// <summary>
    /// Whether this tile causes damage.
    /// </summary>
    public bool IsDamaging { get; set; }

    /// <summary>
    /// Whether this tile is liquid (water/lava).
    /// </summary>
    public bool IsLiquid { get; set; }

    /// <summary>
    /// Custom properties for game-specific behavior.
    /// </summary>
    public Dictionary<string, object> Properties { get; } = new();
}

/// <summary>
/// Types of tile collision.
/// </summary>
public enum TileCollisionType
{
    None,
    Full,
    TopOnly,      // Platform - only solid from above
    SlopeLeft,    // 45 degree slope going up to the left
    SlopeRight,   // 45 degree slope going up to the right
    HalfBottom,   // Only bottom half is solid
    HalfTop,      // Only top half is solid
    HalfLeft,     // Only left half is solid
    HalfRight     // Only right half is solid
}

/// <summary>
/// A single layer of tiles in a tile map.
/// </summary>
public class TileLayer
{
    private int[,] _tiles;

    /// <summary>
    /// Name of the layer.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Width in tiles.
    /// </summary>
    public int Width { get; }

    /// <summary>
    /// Height in tiles.
    /// </summary>
    public int Height { get; }

    /// <summary>
    /// Whether this layer is visible.
    /// </summary>
    public bool IsVisible { get; set; } = true;

    /// <summary>
    /// Opacity of the layer (0-1).
    /// </summary>
    public float Opacity { get; set; } = 1.0f;

    /// <summary>
    /// Parallax scrolling factor.
    /// </summary>
    public Vector2D ParallaxFactor { get; set; } = Vector2D.One;

    /// <summary>
    /// Offset of the layer.
    /// </summary>
    public Vector2D Offset { get; set; }

    /// <summary>
    /// Z-order for rendering.
    /// </summary>
    public int ZOrder { get; set; }

    public TileLayer(int width, int height)
    {
        Width = width;
        Height = height;
        _tiles = new int[width, height];
        
        // Initialize with -1 (no tile)
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                _tiles[x, y] = -1;
            }
        }
    }

    /// <summary>
    /// Gets the tile ID at a position.
    /// </summary>
    public int GetTile(int x, int y)
    {
        if (x < 0 || x >= Width || y < 0 || y >= Height)
            return -1;
        return _tiles[x, y];
    }

    /// <summary>
    /// Sets the tile ID at a position.
    /// </summary>
    public void SetTile(int x, int y, int tileId)
    {
        if (x >= 0 && x < Width && y >= 0 && y < Height)
        {
            _tiles[x, y] = tileId;
        }
    }

    /// <summary>
    /// Fills a region with a tile ID.
    /// </summary>
    public void Fill(int x, int y, int width, int height, int tileId)
    {
        for (int tx = x; tx < x + width && tx < Width; tx++)
        {
            for (int ty = y; ty < y + height && ty < Height; ty++)
            {
                if (tx >= 0 && ty >= 0)
                {
                    _tiles[tx, ty] = tileId;
                }
            }
        }
    }

    /// <summary>
    /// Clears all tiles.
    /// </summary>
    public void Clear()
    {
        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                _tiles[x, y] = -1;
            }
        }
    }

    /// <summary>
    /// Gets the raw tile data.
    /// </summary>
    public int[,] GetTileData() => _tiles;

    /// <summary>
    /// Sets the tile data from an array.
    /// </summary>
    public void SetTileData(int[,] data)
    {
        if (data.GetLength(0) != Width || data.GetLength(1) != Height)
        {
            throw new ArgumentException("Tile data dimensions don't match layer dimensions.");
        }
        _tiles = (int[,])data.Clone();
    }
}

/// <summary>
/// A tile map containing multiple layers.
/// </summary>
public class TileMap
{
    private readonly List<TileLayer> _layers = new();

    /// <summary>
    /// Tile set used for rendering.
    /// </summary>
    public TileSet? TileSet { get; set; }

    /// <summary>
    /// Width in tiles.
    /// </summary>
    public int Width { get; }

    /// <summary>
    /// Height in tiles.
    /// </summary>
    public int Height { get; }

    /// <summary>
    /// Tile width in pixels.
    /// </summary>
    public int TileWidth => TileSet?.TileWidth ?? 16;

    /// <summary>
    /// Tile height in pixels.
    /// </summary>
    public int TileHeight => TileSet?.TileHeight ?? 16;

    /// <summary>
    /// Total width in pixels.
    /// </summary>
    public int PixelWidth => Width * TileWidth;

    /// <summary>
    /// Total height in pixels.
    /// </summary>
    public int PixelHeight => Height * TileHeight;

    /// <summary>
    /// All layers in the tile map.
    /// </summary>
    public IReadOnlyList<TileLayer> Layers => _layers;

    public TileMap(int width, int height)
    {
        Width = width;
        Height = height;
    }

    /// <summary>
    /// Creates a new layer.
    /// </summary>
    public TileLayer CreateLayer(string name)
    {
        var layer = new TileLayer(Width, Height)
        {
            Name = name,
            ZOrder = _layers.Count
        };
        _layers.Add(layer);
        return layer;
    }

    /// <summary>
    /// Gets a layer by name.
    /// </summary>
    public TileLayer? GetLayer(string name)
    {
        return _layers.Find(l => l.Name == name);
    }

    /// <summary>
    /// Gets a layer by index.
    /// </summary>
    public TileLayer? GetLayer(int index)
    {
        if (index >= 0 && index < _layers.Count)
            return _layers[index];
        return null;
    }

    /// <summary>
    /// Removes a layer.
    /// </summary>
    public bool RemoveLayer(string name)
    {
        var layer = GetLayer(name);
        if (layer != null)
        {
            _layers.Remove(layer);
            return true;
        }
        return false;
    }

    /// <summary>
    /// Converts world coordinates to tile coordinates.
    /// </summary>
    public (int x, int y) WorldToTile(Vector2D worldPos)
    {
        return (
            (int)MathF.Floor(worldPos.X / TileWidth),
            (int)MathF.Floor(worldPos.Y / TileHeight)
        );
    }

    /// <summary>
    /// Converts tile coordinates to world coordinates (top-left corner).
    /// </summary>
    public Vector2D TileToWorld(int tileX, int tileY)
    {
        return new Vector2D(tileX * TileWidth, tileY * TileHeight);
    }

    /// <summary>
    /// Gets the tile bounds in world coordinates.
    /// </summary>
    public RectangleF GetTileBounds(int tileX, int tileY)
    {
        return new RectangleF(
            tileX * TileWidth,
            tileY * TileHeight,
            TileWidth,
            TileHeight
        );
    }

    /// <summary>
    /// Checks if a tile position is within bounds.
    /// </summary>
    public bool IsValidTile(int x, int y)
    {
        return x >= 0 && x < Width && y >= 0 && y < Height;
    }

    /// <summary>
    /// Draws the tile map using a Renderer2D.
    /// </summary>
    public void Draw(Renderer2D renderer, RectangleF visibleArea)
    {
        if (TileSet?.Texture == null) return;

        var tileSet = TileSet;

        // Calculate visible tile range for culling
        int startX = Math.Max(0, (int)MathF.Floor(visibleArea.Left / TileWidth) - 1);
        int startY = Math.Max(0, (int)MathF.Floor(visibleArea.Top / TileHeight) - 1);
        int endX = Math.Min(Width, (int)MathF.Ceiling(visibleArea.Right / TileWidth) + 1);
        int endY = Math.Min(Height, (int)MathF.Ceiling(visibleArea.Bottom / TileHeight) + 1);

        // Render each visible layer
        foreach (var layer in _layers.OrderBy(l => l.ZOrder))
        {
            if (!layer.IsVisible) continue;

            for (int y = startY; y < endY; y++)
            {
                for (int x = startX; x < endX; x++)
                {
                    int tileId = layer.GetTile(x, y);
                    if (tileId < 0) continue;

                    var srcRect = tileSet.GetTileSourceRect(tileId);
                    var destPos = new Vector2D(x * TileWidth + layer.Offset.X, y * TileHeight + layer.Offset.Y);
                    
                    // Create sprite on the fly for tile rendering
                    var sprite = Sprite.FromRegion(tileSet.Texture, srcRect);
                    renderer.DrawSprite(sprite, destPos, alpha: layer.Opacity);
                }
            }
        }
    }
}

/// <summary>
/// Renderer for tile maps.
/// </summary>
public class TileMapRenderer
{
    private readonly SKPaint _paint;

    public TileMapRenderer()
    {
        _paint = new SKPaint
        {
            IsAntialias = false,
            FilterQuality = SKFilterQuality.None
        };
    }

    /// <summary>
    /// Renders a tile map.
    /// </summary>
    public void Render(SKCanvas canvas, TileMap tileMap, Camera camera)
    {
        if (tileMap.TileSet?.Texture == null) return;

        var tileSet = tileMap.TileSet;
        var texture = tileSet.Texture;

        // Calculate visible tile range for culling
        var visible = camera.VisibleArea;
        int startX = Math.Max(0, (int)MathF.Floor(visible.Left / tileMap.TileWidth) - 1);
        int startY = Math.Max(0, (int)MathF.Floor(visible.Top / tileMap.TileHeight) - 1);
        int endX = Math.Min(tileMap.Width, (int)MathF.Ceiling(visible.Right / tileMap.TileWidth) + 1);
        int endY = Math.Min(tileMap.Height, (int)MathF.Ceiling(visible.Bottom / tileMap.TileHeight) + 1);

        // Render each visible layer
        foreach (var layer in tileMap.Layers.OrderBy(l => l.ZOrder))
        {
            if (!layer.IsVisible) continue;

            _paint.Color = new SKColor(255, 255, 255, (byte)(layer.Opacity * 255));

            // Apply parallax offset
            var offset = layer.Offset;
            if (layer.ParallaxFactor != Vector2D.One)
            {
                offset += camera.Position * (Vector2D.One - layer.ParallaxFactor);
            }

            for (int y = startY; y < endY; y++)
            {
                for (int x = startX; x < endX; x++)
                {
                    int tileId = layer.GetTile(x, y);
                    if (tileId < 0) continue;

                    var srcRect = tileSet.GetTileSourceRect(tileId);
                    var destRect = new SKRect(
                        x * tileMap.TileWidth + offset.X,
                        y * tileMap.TileHeight + offset.Y,
                        (x + 1) * tileMap.TileWidth + offset.X,
                        (y + 1) * tileMap.TileHeight + offset.Y
                    );

                    canvas.DrawBitmap(texture, 
                        new SKRect(srcRect.Left, srcRect.Top, srcRect.Right, srcRect.Bottom),
                        destRect, _paint);
                }
            }
        }
    }

    /// <summary>
    /// Renders a single layer.
    /// </summary>
    public void RenderLayer(SKCanvas canvas, TileMap tileMap, TileLayer layer, Camera camera)
    {
        if (!layer.IsVisible || tileMap.TileSet?.Texture == null) return;

        var tileSet = tileMap.TileSet;
        var texture = tileSet.Texture;

        var visible = camera.VisibleArea;
        int startX = Math.Max(0, (int)MathF.Floor(visible.Left / tileMap.TileWidth) - 1);
        int startY = Math.Max(0, (int)MathF.Floor(visible.Top / tileMap.TileHeight) - 1);
        int endX = Math.Min(tileMap.Width, (int)MathF.Ceiling(visible.Right / tileMap.TileWidth) + 1);
        int endY = Math.Min(tileMap.Height, (int)MathF.Ceiling(visible.Bottom / tileMap.TileHeight) + 1);

        _paint.Color = new SKColor(255, 255, 255, (byte)(layer.Opacity * 255));

        var offset = layer.Offset;
        if (layer.ParallaxFactor != Vector2D.One)
        {
            offset += camera.Position * (Vector2D.One - layer.ParallaxFactor);
        }

        for (int y = startY; y < endY; y++)
        {
            for (int x = startX; x < endX; x++)
            {
                int tileId = layer.GetTile(x, y);
                if (tileId < 0) continue;

                var srcRect = tileSet.GetTileSourceRect(tileId);
                var destRect = new SKRect(
                    x * tileMap.TileWidth + offset.X,
                    y * tileMap.TileHeight + offset.Y,
                    (x + 1) * tileMap.TileWidth + offset.X,
                    (y + 1) * tileMap.TileHeight + offset.Y
                );

                canvas.DrawBitmap(texture,
                    new SKRect(srcRect.Left, srcRect.Top, srcRect.Right, srcRect.Bottom),
                    destRect, _paint);
            }
        }
    }
}
